namespace Tino.Domain.Billing;

public sealed class Purchase
{
    private Purchase() { }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public Guid StoryId { get; private set; }
    public string StorySlug { get; private set; } = "";
    public string? StripePaymentIntentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "usd";
    public PurchaseStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Purchase Create(
        Guid customerId,
        Guid storyId,
        string storySlug,
        string? stripePaymentIntentId,
        decimal amount,
        string currency)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (storyId == Guid.Empty) throw new ArgumentException("Story id is required.", nameof(storyId));
        ArgumentException.ThrowIfNullOrWhiteSpace(storySlug);
        if (amount <= 0) throw new ArgumentException("Amount must be positive.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.", nameof(currency));

        return new Purchase
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            StoryId = storyId,
            StorySlug = storySlug.Trim(),
            StripePaymentIntentId = stripePaymentIntentId,
            Amount = amount,
            Currency = currency.Trim().ToLowerInvariant(),
            Status = PurchaseStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkSucceeded(string? stripePaymentIntentId = null)
    {
        Status = PurchaseStatus.Succeeded;
        if (!string.IsNullOrWhiteSpace(stripePaymentIntentId))
            StripePaymentIntentId = stripePaymentIntentId;
    }

    public void MarkFailed(string? stripePaymentIntentId = null)
    {
        Status = PurchaseStatus.Failed;
        if (!string.IsNullOrWhiteSpace(stripePaymentIntentId))
            StripePaymentIntentId = stripePaymentIntentId;
    }

    public void MarkRefunded() => Status = PurchaseStatus.Refunded;
}

public enum PurchaseStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    Canceled
}

