using Tino.Domain.Billing;

namespace Tino.Tests;

public sealed class BillingTests
{
    private static readonly DateTimeOffset Future = DateTimeOffset.UtcNow.AddDays(10);

    [Fact]
    public void ActiveSubscription_WithFuturePeriod_GrantsAccess()
    {
        var subscription = CreateSubscription(SubscriptionStatus.Active, Future);

        Assert.True(subscription.IsActive());
    }

    [Fact]
    public void ScheduledCancellation_KeepsAccessUntilPeriodEnd()
    {
        var subscription = CreateSubscription(SubscriptionStatus.Active, Future);

        subscription.ScheduleCancellation();

        Assert.True(subscription.CancelAtPeriodEnd);
        Assert.True(subscription.IsActive());
    }

    [Fact]
    public void Reactivate_RemovesScheduledCancellation()
    {
        var subscription = CreateSubscription(SubscriptionStatus.Active, Future);
        subscription.ScheduleCancellation();

        subscription.Reactivate();

        Assert.False(subscription.CancelAtPeriodEnd);
        Assert.Null(subscription.CanceledAt);
        Assert.True(subscription.IsActive());
    }

    [Fact]
    public void Cancellation_RevokesAccess()
    {
        var subscription = CreateSubscription(SubscriptionStatus.Active, Future);

        subscription.Cancel();

        Assert.Equal(SubscriptionStatus.Canceled, subscription.Status);
        Assert.False(subscription.IsActive());
        Assert.Throws<InvalidOperationException>(() => subscription.Reactivate());
    }

    [Fact]
    public void ExpiredPeriod_DoesNotGrantAccess()
    {
        var subscription = CreateSubscription(SubscriptionStatus.Active, DateTimeOffset.UtcNow.AddDays(-1));

        Assert.False(subscription.IsActive());
    }

    [Fact]
    public void Purchase_WhenMarkedSucceeded_HasStripeIntent()
    {
        var purchase = Purchase.Create(Guid.NewGuid(), Guid.NewGuid(), "debt-ocean", null, 199m, "usd");

        purchase.MarkSucceeded("pi_test_123");

        Assert.Equal(PurchaseStatus.Succeeded, purchase.Status);
        Assert.Equal("pi_test_123", purchase.StripePaymentIntentId);
    }

    [Fact]
    public void SubscriptionPlan_RejectsInvalidSlug()
    {
        Assert.Throws<ArgumentException>(() => SubscriptionPlan.Create(
            "Monthly", "Bad Slug", "A plan.", 500m, "usd",
            BillingInterval.Month, 1, Array.Empty<string>()));
    }

    private static Subscription CreateSubscription(SubscriptionStatus status, DateTimeOffset periodEnd) =>
        Subscription.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "sub_test",
            status,
            DateTimeOffset.UtcNow.AddDays(-1),
            periodEnd);
}

