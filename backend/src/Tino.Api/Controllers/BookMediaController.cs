using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tino.Application;
using Tino.Application.Billing;
using Tino.Infrastructure;

namespace Tino.Api.Controllers;

[ApiController]
[Route("api/v1/media")]
public sealed class BookMediaController(
    IStoryCatalogue catalogue,
    IBillingService billing,
    TinoDbContext db) : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, int> PageCounts = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["if-only-i-had-known"] = 21,
        ["the-debt-deeper-than-an-ocean"] = 17
    };

    /// <summary>Return the full text edition only to an account with current story access.</summary>
    [AllowAnonymous]
    [HttpGet("{slug}/text")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FullText(string slug, CancellationToken cancellationToken)
    {
        if (!PageCounts.ContainsKey(slug)) return NotFound();
        var story = await catalogue.FindPublishedAsync(slug, cancellationToken);
        if (story is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        if (!User.IsInRole(TinoRoles.Administrator))
        {
            var entitlement = await billing.CheckEntitlementAsync(userId, story.Id, cancellationToken);
            if (!entitlement.HasAccess) return Forbid();
        }

        await using var privateRead = await db.Database.BeginTransactionAsync(cancellationToken);
        await SetMediaReaderAsync(userId, cancellationToken);
        var edition = await db.Database.SqlQueryRaw<string>(
                """
                SELECT "Edition"::text AS "Value"
                FROM catalogue."StoryTextEditions"
                WHERE "StoryId" = {0}
                """,
                story.Id)
            .SingleOrDefaultAsync(cancellationToken);
        await privateRead.CommitAsync(cancellationToken);
        if (edition is null) return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        return Content(edition, "application/json");
    }

    /// <summary>Serve a preview page or an entitlement-protected full-book page.</summary>
    [AllowAnonymous]
    [HttpGet("{slug}/pages/{pageNumber:int}")]
    [Produces("image/jpeg")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Page(string slug, int pageNumber, CancellationToken cancellationToken)
    {
        if (!PageCounts.TryGetValue(slug, out var count) || pageNumber < 1 || pageNumber > count)
            return NotFound();

        var story = await catalogue.FindPublishedAsync(slug, cancellationToken);
        if (story is null) return NotFound();

        // Keep the cover and the first two illustrated pages available as a preview.
        var isPublicPreview = slug switch
        {
            "if-only-i-had-known" => pageNumber is 1 or 2 or 3,
            "the-debt-deeper-than-an-ocean" => pageNumber is 1 or 2,
            _ => false
        };

        string? administratorId = null;
        if (!isPublicPreview)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Unauthorized();
            if (User.IsInRole(TinoRoles.Administrator))
                administratorId = userId;
            else
            {
                var entitlement = await billing.CheckEntitlementAsync(userId, story.Id, cancellationToken);
                if (!entitlement.HasAccess) return Forbid();
            }
        }

        await using var privateRead = administratorId is null
            ? null
            : await db.Database.BeginTransactionAsync(cancellationToken);
        if (administratorId is not null)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('tino.media_user_id', {administratorId}, true)",
                cancellationToken);
        }

        var imageBytes = await db.Database.SqlQueryRaw<byte[]>(
                """
                SELECT "ImageBytes" AS "Value"
                FROM catalogue."StoryMediaPages"
                WHERE "StoryId" = {0} AND "PageNumber" = {1}
                """,
                story.Id,
                pageNumber)
            .SingleOrDefaultAsync(cancellationToken);
        if (privateRead is not null)
            await privateRead.CommitAsync(cancellationToken);
        if (imageBytes is null)
            return NotFound();

        Response.Headers.CacheControl = isPublicPreview ? "public, max-age=3600" : "private, no-store";
        return File(imageBytes, "image/jpeg", enableRangeProcessing: true);
    }

    private Task<int> SetMediaReaderAsync(string userId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT set_config('tino.media_user_id', {userId}, true)",
            cancellationToken);

}

