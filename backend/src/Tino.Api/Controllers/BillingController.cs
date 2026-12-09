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
            return BadRequest(new ProblemDetaiómø¶‰žËkºwµçBÐÐ¢ÒÀÐ¢%7—7FVÒäÖVÖ÷'’äFF#¢°Ð¢'G—R#¢%G&ç6—F—fR"ÀÐ¢'&W6öÇfVB#¢#‚ãã"ÀÐ¢&6öçFVçD†6‚#¢$%e—VV36¥c#4TÕ$FU#tG#÷‡ƒs3c–E§¤£”•w“'‡–Çf#E–e‡7%W‡7v3EUu––B÷F£G¥¤³S‡Tu§ã%u–DÖ†ÔsÓÒ Ð¢ÒÀÐ¢%7—7FVÒå6V7W&—G’ä7'—Föw&‡’å¶72#¢°Ð¢'G—R#¢%G&ç6—F—fR"ÀÐ¢'&W6öÇfVB#¢#’ãã"ÀÐ¢&6öçFVçD†6‚#¢%•3%—Dãfdf¦ÅDD•’·V6¦&'$WgtÖãs“g"µdÅE'"óT÷“fr¶’¶Óvä–÷Sƒ4¶ä¤6ä4¶æ$’³VUd¥&·3e6ô…7WEÓÒ Ð¢ÒÀÐ¢%7—7FVÒå6V7W&—G’ä7'—Föw&‡’å&÷FV7FVDFF#¢°Ð¢'G—R#¢%G&ç6—F—fR"ÀÐ¢'&W6öÇfVB#¢#’ãã"ÀÐ¢&6öçFVçD†6‚#¢'3‡•U—U•—Rµwd&F„Äs·—$w&³–vµ–WU†d5‡5Gw–Wu7”Ws†„fÅsFäó“„äsS%—”“Ó"³–ò³s–ƒ%'EÓÒ Ð¢ÒÀÐ¢'F–æòæÆ–6F–öâ#¢°Ð¢'G—R#¢%&ö¦V7B"ÀÐ¢&FWVæFVæ6–W2#¢°Ð¢%F–æòäFöÖ–â#¢%³ããÂ’ Ð¢ÐÐ¢ÒÀÐ¢'F–æòæFöÖ–â#¢°Ð¢'G—R#¢%&ö¦V7B Ð¢ÒÀÐ¢'F–æòæ–æg&7G'V7GW&R#¢°Ð¢'G—R#¢%&ö¦V7B"ÀÐ¢&FWVæFVæ6–W2#¢°Ð¢$Ö–7&÷6ögBä7æWD6÷&Rä–FVçF—G’äVçF—G”g&ÖWv÷&´6÷&R#¢%³ããBÂ’"ÀÐ¢$Ö–7&÷6ögBäVçF—G”g&ÖWv÷&´6÷&Rå7Å6W'fW"#¢%³ããBÂ’"ÀÐ¢$çw7ÂäVçF—G”g&ÖWv÷&´6÷&Rå÷7Fw&U5Â#¢%³ãã2Â’"ÀÐ¢%7G&—RææWB#¢%³S"ããÂ’"ÀÐ¢%F–æòäÆ–6F–öâ#¢%³ããÂ’ Ð¢ÐÐ¢ÒÀÐ¢'F–æòç÷7Fw&W6Ö–w&F–öç2#¢°Ð¢'G—R#¢%&ö¦V7B"ÀÐ¢&FWVæFVæ6–W2#¢°Ð¢$çw7ÂäVçF—G”g&ÖWv÷&´6÷&Rå÷7Fw&U5Â#¢%³ãã2Â’"ÀÐ¢%F–æòä–æg&7G'V7GW&R#¢%³ããÂ’ Ð¢ÐÐ¢ÐÐ¢ÐÐ¢ÐÐ§Ð