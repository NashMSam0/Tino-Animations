namespace Tino.Domain.Billing;

public sealed class Payment
{
    private Payment() { }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public string? StripePaymentIntentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "";
    public PaymentStatus Status { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Payment Create(
        Guid customerId,
        string? stripePaymentIntentId,
        decimal amount,
        string currency,
        string? description = null)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (amount <= 0) throw new ArgumentException("Amount must be positive.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.", nameof(currency));

        return new Payment
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            StripePaymentIntentId = stripePaymentIntentId,
            Amount = amount,
            Currency = currency.Trim().ToLowerInvariant(),
            Status = PaymentStatus.Pending,
            Description = description,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkSucceeded(string? stripePaymentIntentId = null)
    {
        Status = PaymentStatus.Succeeded;
        if (!string.IsNullOrWhiteSpace(stripePaymentIntentId))
            StripePaymentIntentId = stripePaymentIntentId;
    }

    public void MarkFailed(string? stripePaymentIntentId = null)
    {
        Status = PaymentStatus.Failed;
        if (!string.IsNullOrWhiteSpace(stripePaymentIntentId))
            StripePaymentIntentId = stripePaymentIntentId;
    }

    public void MarkRefunded()
    {
        Status = PaymentStatus.Refunded;
    }
}

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    Refunded,
    Canceled
}

