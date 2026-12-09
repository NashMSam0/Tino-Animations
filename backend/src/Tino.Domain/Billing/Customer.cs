namespace Tino.Domain.Billing;

public sealed class Customer
{
    private Customer() { }

    public Guid Id { get; private set; }
    public string ExternalUserId { get; private set; } = ""; // Identity user id
    public string? StripeCustomerId { get; private set; }
    public string Email { get; private set; } = "";
    public IReadOnlyList<Subscription> Subscriptions { get; private set; } = Array.Empty<Subscription>();
    public DateTimeOffset CreatedAt { get; private set; }

    public static Customer Create(string externalUserId, string email, string? stripeCustomerId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(externalUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        email = email.Trim().ToLowerInvariant();

        return new Customer
        {
            Id = Guid.NewGuid(),
            ExternalUserId = externalUserId,
            StripeCustomerId = stripeCustomerId,
            Email = email,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void LinkStripeCustomer(string stripeCustomerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stripeCustomerId);
        StripeCustomerId = stripeCustomerId;
    }

    public void UpdateEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Email = email.Trim().ToLowerInvariant();
    }
}

