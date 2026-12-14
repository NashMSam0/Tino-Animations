using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tino.Application;
using Tino.Application.Billing;

namespace Tino.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class BillingController(
    IBillingService billing,
    IStoryCatalogue catalogue,
    IConfiguration configuration,
    ILogger<BillingController> logger) : ControllerBase
{
    /// <summary>List the active subscription plans loaded from the database.</summary>
    [HttpGet("plans")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<PlanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PlanDto>>> ListPlans(CancellationToken cancellationToken) =>
        Ok(await billing.ListActivePlansAsync(cancellationToken));

    /// <summary>Create a Stripe Checkout Session for a subscription plan.</summary>
    [HttpPost("checkout")]
    [Authorize]
    [ProducesResponseType<CheckoutSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CheckoutSessionDto>> Checkout(
        CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Billing:SalesEnabled", false))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails { Title = "Checkout is not enabled until production payments are configured." });
        if (string.IsNullOrWhiteSpace(request.PlanSlug))
            return ValidationProblem(new ValidationProblemDetails { Detail = "PlanSlug is required." });
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var email = CurrentUserEmail() ?? "";
        var result = await billing.CreateCheckoutSessionAsync(
            userId,
            email,
            request.PlanSlug.Trim(),
            ResolveUrl(request.SuccessUrl, "/membership?checkout=success"),
            ResolveUrl(request.CancelUrl, "/membership?checkout=cancelled"),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Create a Stripe Checkout Session for a one-story purchase.</summary>
    [HttpPost("checkout/story/{slug}")]
    [Authorize]
    [ProducesResponseType<CheckoutSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CheckoutSessionDto>> CheckoutStory(
        string slug,
        CreateStoryCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Billing:SalesEnabled", false))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails { Title = "Checkout is not enabled until production payments are configured." });
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var story = await catalogue.FindPublishedAsync(slug, cancellationToken);
        if (story is null) return NotFound();
        if (!story.IsForSale)
            return Conflict(new ProblemDetails { Title = "This story is available as a preview and is not for sale." });
        var email = CurrentUserEmail() ?? "";

        var result = await billing.CreateStoryCheckoutAsync(
            userId,
            email,
            story.Id,
            story.Slug,
            story.Title,
            ResolveUrl(request.SuccessUrl, $"/read/{story.Slug}?checkout=success"),
            ResolveUrl(request.CancelUrl, $"/story/{story.Slug}?checkout=cancelled"),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Get the signed-in account's latest subscription.</summary>
    [HttpGet("subscriptions/current")]
    [Authorize]
    [ProducesResponseType<SubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SubscriptionDto?>> CurrentSubscription(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        return Ok(await billing.GetCurrentSubscriptionAsync(userId, cancellationToken));
    }

    /// <summary>Schedule the current subscription to cancel at the period end.</summary>
    [HttpPost("subscriptions/cancel")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelSubscription(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        try
        {
            await billing.CancelSubscriptionAsync(userId, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = exception.Message });
        }
    }

    /// <summary>Remove a scheduled cancellation before the period ends.</summary>
    [HttpPost("subscriptions/reactivate")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivateSubscription(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        try
        {
            await billing.ReactivateSubscriptionAsync(userId, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Title = exception.Message });
        }
    }

    /// <summary>Check whether the signed-in account can read a published story.</summary>
    [HttpGet("entitlements/{slug}")]
    [Authorize]
    [ProducesResponseType<EntitlementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<EntitlementDto>> Entitlement(string slug, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var story = await catalogue.FindPublishedAsync(slug, cancellationToken);
        if (story is null) return NotFound();

        if (User.IsInRole(TinoRoles.Administrator))
            return Ok(new EntitlementDto(story.Id, story.Slug, true, "Administrator access"));

        var result = await billing.CheckEntitlementAsync(userId, story.Id, cancellationToken);
        return Ok(result with { Slug = story.Slug });
    }

    /// <summary>Receive signed Stripe events. The raw request body is verified by the billing service.</summary>
    [HttpPost("webhooks/stripe")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StripeWebhook(CancellationToken cancellationToken)
    {
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(signature))
            return BadRequest(new ProblemDetails { Title = "Missing Stripe-Signature header." });

        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        try
        {
            await billing.HandleStripeWebhookAsync(body, signature, cancellationToken);
            return Ok();
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("signature", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails { Title = "Invalid Stripe webhook signature." });
        }
        catch (InvalidOperationException exception)
        {
            logger.LogError(exception, "Stripe webhook processing failed.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ProblemDetails { Title = "Webhook processing failed." });
        }
    }

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string? CurrentUserEmail() => User.FindFirstValue(ClaimTypes.Email);

    private string ResolveUrl(string? supplied, string fallback)
    {
        var baseUrl = configuration["Stripe:FrontendBaseUrl"] ?? "http://127.0.0.1:4200";
        if (!string.IsNullOrWhiteSpace(supplied))
        {
            if (Uri.TryCreate(supplied, UriKind.Absolute, out var absolute) &&
                absolute.Scheme is "http" or "https")
                return absolute.ToString();
            if (supplied.StartsWith('/'))
                return new Uri(new Uri(baseUrl), supplied).ToString();
        }
        return new Uri(new Uri(baseUrl), fallback).ToString();
    }
}

