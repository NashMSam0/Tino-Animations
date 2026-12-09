namespace Tino.Application.Billing;

public sealed record PlanDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Amount,
    string Currency,
    string Interval,
    int IntervalCount,
    IReadOnlyList<string> Features,
    bool IsActive);

public sealed record CreateCheckoutRequest(string? PlanSlug, string? SuccessUrl, string? CancelUrl);

public sealed record CreateStoryCheckoutRequest(string? SuccessUrl, string? CancelUrl);

public sealed record CheckoutSessionDto(string CheckoutUrl, string SessionId);

public sealed record SubscriptionDto(
    Guid Id,
    string PlanName,
    string PlanSlug,
    SubscriptionStatusDto Status,
    DateTimeOffset? CurrentPeriodStart,
    DateTimeOffset? CurrentPeriodEnd,
    bool CancelAtPeriodEnd,
    DateTimeOffset? CanceledAt,
    bool IsActive);

public enum SubscriptionStatusDto
{
    Incomplete,
    IncompleteExpired,
    Trialling,
    Active,
    PastDue,
    Canceled,
    Unpaid,
    Paused
}

public sealed record EntitlementDto(Guid StoryId, string Slug, bool HasAccess, string? Reason);

public interface IBillingService
{
    Task<IReadOnlyList<PlanDto>> ListActivePlansAsync(CancellationToken cancellationToken = default);
    Task<PlanDto?> GetPlanBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<CheckoutSessionDto> CreateCheckoutSessionAsync(
        string externalUserId,
        string email,
        string planSlug,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default);
    Task<CheckoutSessionDto> CreateStoryCheckoutAsync(
        string externalUserId,
        string email,
        Guid storyId,
        string storySlug,
        string storyTitle,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default);
    Task<SubscriptionDto?> GetCurrentSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default);
    Task CancelSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default);
    Task ReactivateSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default);
    Task<EntitlementDto> CheckEntitlementAsync(
        string externalUserId,
        Guid storyId,
        CancellationToken cancellationToken = default);
    Task HandleStripeWebhookAsync(
        string stripeEventJson,
        string stripeSignatureHeader,
        CancellationToken cancellationToken = default);
}

