namespace Tino.Domain.Billing;

public sealed class Subscription
{
    private Subscription() { }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public Guid PlanId { get; private set; }
    public SubscriptionPlan Plan { get; private set; } = null!;
    public string? StripeSubscriptionId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTimeOffset? CurrentPeriodStart { get; private set; }
    public DateTimeOffset? CurrentPeriodEnd { get; private set; }
    public bool CancelAtPeriodEnd { get; private set; }
    public DateTimeOffset? CanceledAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Subscription Create(
        Guid customerId,
        Guid planId,
        string? stripeSubscriptionId,
        SubscriptionStatus status,
        DateTimeOffset? currentPeriodStart,
        DateTimeOffset? currentPeriodEnd,
        bool cancelAtPeriodEnd = false)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (planId == Guid.Empty) throw new ArgumentException("Plan id is required.", nameof(planId));

        return new Subscription
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            PlanId = planId,
            StripeSubscriptionId = stripeSubscriptionId,
            Status = status,
            CurrentPeriodStart = currentPeriodStart,
            CurrentPeriodEnd = currentPeriodEnd,
            CancelAtPeriodEnd = cancelAtPeriodEnd,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void UpdateStripeDetails(
        string stripeSubscriptionId,
        SubscriptionStatus status,
        DateTimeOffset? currentPeriodStart,
        DateTimeOffset? currentPeriodEnd,
        bool cancelAtPeriodEnd)
    {
        StripeSubscriptionId = stripeSubscriptionId;
        Status = status;
        CurrentPeriodStart = currentPeriodStart;
        CurrentPeriodEnd = currentPeriodEnd;
        CancelAtPeriodEnd = cancelAtPeriodEnd;

        if (status == SubscriptionStatus.Canceled)
            CanceledAt ??= DateTimeOffset.UtcNow;
        else if (!cancelAtPeriodEnd)
            CanceledAt = null;
    }

    /// <summary>Schedule the Stripe subscription to end at the current period end.</summary>
    public void ScheduleCancellation(DateTimeOffset? scheduledAt = null)
    {
        if (Status == SubscriptionStatus.Canceled)
            throw new InvalidOperationException("A canceled subscription cannot be scheduled again.");

        CancelAtPeriodEnd = true;
        CanceledAt = scheduledAt;
    }

    /// <summary>Mark the subscription as fully canceled after Stripe confirms cancellation.</summary>
    public void Cancel(DateTimeOffset? canceledAt = null)
    {
        Status = SubscriptionStatus.Canceled;
        CanceledAt = canceledAt ?? DateTimeOffset.UtcNow;
        CancelAtPeriodEnd = false;
    }

    /// <summary>Remove a scheduled cancellation while the subscription is still active.</summary>
    public void Reactivate()
    {
        if (Status == SubscriptionStatus.Canceled)
            throw new InvalidOperationException("A fully canceled subscription requires a new checkout.");
        if (!CancelAtPeriodEnd)
            throw new InvalidOperationException("This subscription has no scheduled cancellation to reactivate.");

        CancelAtPeriodEnd = false;
        CanceledAt = null;
    }

    public bool IsActive() =>
        (Status == SubscriptionStatus.Active || Status == SubscriptionStatus.Trialling) &&
        CurrentPeriodEnd.HasValue &&
        CurrentPeriodEnd.Value > DateTimeOffset.UtcNow;
}

public enum SubscriptionStatus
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

