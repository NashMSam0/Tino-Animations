namespace Tino.Domain.Billing;

public sealed class SubscriptionPlan
{
    private SubscriptionPlan() { }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Slug { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal Amount { get; private set; } // in minor currency units (cents)
    public string Currency { get; private set; } = "usd";
    public BillingInterval Interval { get; private set; }
    public int IntervalCount { get; private set; } = 1;
    public IReadOnlyList<string> Features { get; private set; } = Array.Empty<string>();
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static SubscriptionPlan Create(
        string name,
        string slug,
        string description,
        decimal amount,
        string currency,
        BillingInterval interval,
        int intervalCount,
        IReadOnlyList<string> features,
        bool isActive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (amount <= 0) throw new ArgumentException("Amount must be positive.", nameof(amount));
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.", nameof(currency));
        if (intervalCount < 1) throw new ArgumentException("Interval count must be at least 1.", nameof(intervalCount));
        if (features == null) throw new ArgumentNullException(nameof(features));

        name = name.Trim();
        slug = slug.Trim();
        description = description.Trim();
        currency = currency.Trim().ToLowerInvariant();

        if (slug.Length > 200 || !System.Text.RegularExpressions.Regex.IsMatch(slug, @"^[a-z0-9]+(?:-[a-z0-9]+)*$"))
            throw new ArgumentException("Slug must use lowercase letters, digits and single hyphens.", nameof(slug));

        return new SubscriptionPlan
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            Description = description,
            Amount = amount,
            Currency = currency,
            Interval = interval,
            IntervalCount = intervalCount,
            Features = features.ToList().AsReadOnly(),
            IsActive = isActive,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void UpdateDetails(string name, string description, bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        Name = name.Trim();
        Description = description.Trim();
        IsActive = isActive;
    }

    public void Archive() => IsActive = false;
}

public enum BillingInterval
{
    Month,
    Year
}

