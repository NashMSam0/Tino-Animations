using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using Tino.Application.Billing;
using Tino.Domain.Billing;
using DomainCustomer = Tino.Domain.Billing.Customer;
using DomainPurchase = Tino.Domain.Billing.Purchase;
using DomainSubscription = Tino.Domain.Billing.Subscription;
using DomainSubscriptionStatus = Tino.Domain.Billing.SubscriptionStatus;

namespace Tino.Infrastructure.Billing;

public sealed class StripeBillingService : IBillingService
{
    private readonly TinoDbContext _db;
    private readonly string _secretKey;
    private readonly string _webhookSecret;
    private readonly decimal _storyPriceMinorUnits;
    private readonly string _currency;

    public StripeBillingService(TinoDbContext db, IConfiguration configuration)
    {
        _db = db;
        _secretKey = configuration["Stripe:SecretKey"] ?? "";
        _webhookSecret = configuration["Stripe:WebhookSecret"] ?? "";
        _storyPriceMinorUnits = configuration.GetValue("Billing:StoryPriceMinorUnits", 199m);
        _currency = configuration["Billing:Currency"] ?? "usd";

        if (!string.IsNullOrEmpty(_secretKey))
            StripeConfiguration.ApiKey = _secretKey;
    }

    public async Task<IReadOnlyList<PlanDto>> ListActivePlansAsync(CancellationToken cancellationToken = default)
    {
        var plans = await _db.SubscriptionPlans
            .Where(p => p.IsActive)
            .OrderBy(p => p.Amount)
            .ToListAsync(cancellationToken);
        return plans.Select(MapPlanDto).ToList();
    }

    public async Task<PlanDto?> GetPlanBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var plan = await _db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Slug == slug && p.IsActive, cancellationToken);
        return plan is null ? null : MapPlanDto(plan);
    }

    public async Task<CheckoutSessionDto> CreateCheckoutSessionAsync(
        string externalUserId,
        string email,
        string planSlug,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default)
    {
        RequireStripeKey();
        var plan = await _db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Slug == planSlug && p.IsActive, cancellationToken)
            ?? throw new ArgumentException("Plan not found or inactive.", nameof(planSlug));

        var customer = await GetOrCreateCustomerAsync(externalUserId, email, cancellationToken);
        var metadata = new Dictionary<string, string>
        {
            ["kind"] = "subscription",
            ["planId"] = plan.Id.ToString(),
            ["customerId"] = customer.Id.ToString(),
            ["externalUserId"] = externalUserId
        };

        var options = new SessionCreateOptions
        {
            Customer = customer.StripeCustomerId,
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = plan.Currency,
                        UnitAmount = (long)Math.Round(plan.Amount, 0, MidpointRounding.AwayFromZero),
                        Recurring = new SessionLineItemPriceDataRecurringOptions
                        {
                            Interval = plan.Interval == BillingInterval.Month ? "month" : "year",
                            IntervalCount = plan.IntervalCount
                        },
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = plan.Name,
                            Description = plan.Description
                        }
                    },
                    Quantity = 1
                }
            },
            Mode = "subscription",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = metadata,
            SubscriptionData = new SessionSubscriptionDataOptions { Metadata = metadata }
        };

        var session = await new SessionService().CreateAsync(options, cancellationToken: cancellationToken);
        return new CheckoutSessionDto(session.Url ?? "", session.Id);
    }

    public async Task<CheckoutSessionDto> CreateStoryCheckoutAsync(
        string externalUserId,
        string email,
        Guid storyId,
        string storySlug,
        string storyTitle,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default)
    {
        RequireStripeKey();
        var customer = await GetOrCreateCustomerAsync(externalUserId, email, cancellationToken);
        var metadata = new Dictionary<string, string>
        {
            ["kind"] = "story",
            ["storyId"] = storyId.ToString(),
            ["storySlug"] = storySlug,
            ["customerId"] = customer.Id.ToString(),
            ["externalUserId"] = externalUserId
        };

        var options = new SessionCreateOptions
        {
            Customer = customer.StripeCustomerId,
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = NormaliseCurrency(_currency),
                        UnitAmount = (long)Math.Round(_storyPriceMinorUnits, 0, MidpointRounding.AwayFromZero),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Tino story: {storyTitle}",
                            Description = $"One-story access to {storySlug}."
                        }
                    },
                    Quantity = 1
                }
            },
            Mode = "payment",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = metadata,
            PaymentIntentData = new SessionPaymentIntentDataOptions { Metadata = metadata }
        };

        var session = await new SessionService().CreateAsync(options, cancellationToken: cancellationToken);
        return new CheckoutSessionDto(session.Url ?? "", session.Id);
    }

    public async Task<SubscriptionDto?> GetCurrentSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default)
    {
        var subscription = await GetLatestSubscriptionForUserAsync(externalUserId, cancellationToken);
        return subscription is null ? null : MapSubscriptionDto(subscription);
    }

    public async Task CancelSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default)
    {
        RequireStripeKey();
        var subscription = await GetLatestSubscriptionForUserAsync(externalUserId, cancellationToken)
            ?? throw new InvalidOperationException("No subscription found.");
        if (!subscription.IsActive())
            throw new InvalidOperationException("Only an active subscription can be scheduled for cancellation.");

        if (!string.IsNullOrEmpty(subscription.StripeSubscriptionId))
        {
            await new Stripe.SubscriptionService().UpdateAsync(
                subscription.StripeSubscriptionId,
                new Stripe.SubscriptionUpdateOptions { CancelAtPeriodEnd = true },
                cancellationToken: cancellationToken);
        }

        subscription.ScheduleCancellation();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ReactivateSubscriptionAsync(
        string externalUserId,
        CancellationToken cancellationToken = default)
    {
        RequireStripeKey();
        var subscription = await GetLatestSubscriptionForUserAsync(externalUserId, cancellationToken)
            ?? throw new InvalidOperationException("No subscription found.");
        if (!subscription.CancelAtPeriodEnd || !subscription.IsActive())
            throw new InvalidOperationException("Only a scheduled cancellation can be reactivated.");

        if (!string.IsNullOrEmpty(subscription.StripeSubscriptionId))
        {
            await new Stripe.SubscriptionService().UpdateAsync(
                subscription.StripeSubscriptionId,
                new Stripe.SubscriptionUpdateOptions { CancelAtPeriodEnd = false },
                cancellationToken: cancellationToken);
        }

        subscription.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<EntitlementDto> CheckEntitlementAsync(
        string externalUserId,
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        var slug = await _db.Stories
            .AsNoTracking()
            .Where(s => s.Id == storyId)
            .Select(s => s.Slug)
            .SingleOrDefaultAsync(cancellationToken);
        if (slug is null)
            return new EntitlementDto(storyId, "", false, "Story not found.");

        var subscription = await GetLatestSubscriptionForUserAsync(externalUserId, cancellationToken);
        if (subscription?.IsActive() == true)
            return new EntitlementDto(storyId, slug, true, "Active subscription");

        var purchased = await _db.Purchases.AnyAsync(
            p => p.Customer.ExternalUserId == externalUserId &&
                 p.StoryId == storyId &&
                 p.Status == PurchaseStatus.Succeeded,
            cancellationToken);
        if (purchased)
            return new EntitlementDto(storyId, slug, true, "Purchased story");

        return new EntitlementDto(storyId, slug, false, "No active subscription or purchase");
    }

    public async Task HandleStripeWebhookAsync(
        string stripeEventJson,
        string stripeSignatureHeader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_webhookSecret))
            throw new InvalidOperationException("Stripe:WebhookSecret is not configured.");

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(stripeEventJson, stripeSignatureHeader, _webhookSecret);
        }
        catch (StripeException)
        {
            throw new InvalidOperationException("Invalid Stripe webhook signature.");
        }

        switch (stripeEvent.Type)
        {
            case EventTypes.CheckoutSessionCompleted:
                await HandleCheckoutSessionCompletedAsync(stripeEvent.Data.Object as Session, cancellationToken);
                break;
            case EventTypes.CustomerSubscriptionUpdated:
            case EventTypes.CustomerSubscriptionDeleted:
                await HandleSubscriptionUpdatedAsync(stripeEvent.Data.Object as Stripe.Subscription, cancellationToken);
                break;
            case EventTypes.InvoicePaymentSucceeded:
                await HandleInvoicePaymentAsync(stripeEvent.Data.Object as Invoice, true, cancellationToken);
                break;
            case EventTypes.InvoicePaymentFailed:
                await HandleInvoicePaymentAsync(stripeEvent.Data.Object as Invoice, false, cancellationToken);
                break;
        }
    }

    private async Task<DomainCustomer> GetOrCreateCustomerAsync(
        string externalUserId,
        string email,
        CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .SingleOrDefaultAsync(c => c.ExternalUserId == externalUserId, cancellationToken);

        if (customer is not null && !string.IsNullOrEmpty(customer.StripeCustomerId))
            return customer;

        var stripeCustomer = await new Stripe.CustomerService().CreateAsync(
            new Stripe.CustomerCreateOptions
            {
                Email = email,
                Metadata = new Dictionary<string, string> { ["externalUserId"] = externalUserId }
            },
            cancellationToken: cancellationToken);

        if (customer is null)
        {
            customer = DomainCustomer.Create(externalUserId, email, stripeCustomer.Id);
            _db.Customers.Add(customer);
        }
        else
        {
            customer.LinkStripeCustomer(stripeCustomer.Id);
            customer.UpdateEmail(email);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return customer;
    }

    private async Task<DomainSubscription?> GetLatestSubscriptionForUserAsync(
        string externalUserId,
        CancellationToken cancellationToken)
    {
        return await _db.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Customer.ExternalUserId == externalUserId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task HandleCheckoutSessionCompletedAsync(Session? session, CancellationToken cancellationToken)
    {
        if (session is null) return;

        if (!Guid.TryParse(GetMetadata(session.Metadata, "customerId"), out var customerId))
            return;
        var customer = await _db.Customers.FindAsync([customerId], cancellationToken);
        if (customer is null) return;

        if (session.Mode == "subscription" && !string.IsNullOrEmpty(session.SubscriptionId))
        {
            if (!Guid.TryParse(GetMetadata(session.Metadata, "planId"), out var planId)) return;
            var plan = await _db.SubscriptionPlans.FindAsync([planId], cancellationToken);
            if (plan is null) return;

            var stripeSubscription = await new Stripe.SubscriptionService()
                .GetAsync(session.SubscriptionId, cancellationToken: cancellationToken);
            var (periodStart, periodEnd) = GetSubscriptionPeriod(stripeSubscription);
            var status = MapStripeStatus(stripeSubscription.Status);

            var existing = await _db.Subscriptions
                .SingleOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscription.Id, cancellationToken);
            if (existing is null)
            {
                _db.Subscriptions.Add(DomainSubscription.Create(
                    customerId, planId, stripeSubscription.Id, status, periodStart, periodEnd,
                    stripeSubscription.CancelAtPeriodEnd));
            }
            else
            {
                existing.UpdateStripeDetails(
                    stripeSubscription.Id, status, periodStart, periodEnd, stripeSubscription.CancelAtPeriodEnd);
            }
        }
        else if (session.Mode == "payment")
        {
            if (!Guid.TryParse(GetMetadata(session.Metadata, "storyId"), out var storyId)) return;
            var storySlug = GetMetadata(session.Metadata, "storySlug") ?? "";
            var intentId = session.PaymentIntentId;
            var amount = (session.AmountTotal ?? 0) / 100m;
            if (amount <= 0) amount = _storyPriceMinorUnits / 100m;

            var alreadyRecorded = await _db.Purchases.AnyAsync(
                p => p.CustomerId == customerId &&
                     p.StoryId == storyId &&
                     p.Status == PurchaseStatus.Succeeded &&
                     (intentId == null || p.StripePaymentIntentId == intentId),
                cancellationToken);
            if (alreadyRecorded) return;

            var purchase = DomainPurchase.Create(customerId, storyId, storySlug, intentId, amount, session.Currency ?? _currency);
            purchase.MarkSucceeded(intentId);
            _db.Purchases.Add(purchase);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleSubscriptionUpdatedAsync(Stripe.Subscription? stripeSubscription, CancellationToken cancellationToken)
    {
        if (stripeSubscription is null || string.IsNullOrEmpty(stripeSubscription.Id)) return;

        var subscription = await _db.Subscriptions
            .SingleOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscription.Id, cancellationToken);
        if (subscription is null) return;

        var (periodStart, periodEnd) = GetSubscriptionPeriod(stripeSubscription);
        var status = MapStripeStatus(stripeSubscription.Status);
        subscription.UpdateStripeDetails(
            stripeSubscription.Id, status, periodStart, periodEnd, stripeSubscription.CancelAtPeriodEnd);

        if (status == DomainSubscriptionStatus.Canceled)
            subscription.Cancel();

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleInvoicePaymentAsync(Invoice? invoice, bool succeeded, CancellationToken cancellationToken)
    {
        if (invoice is null) return;
        var subscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId;
        if (string.IsNullOrEmpty(subscriptionId)) return;

        var subscription = await _db.Subscriptions
            .SingleOrDefaultAsync(s => s.StripeSubscriptionId == subscriptionId, cancellationToken);
        if (subscription is null) return;

        var description = $"Invoice {invoice.Id}{(succeeded ? "" : " (failed)")}";
        var alreadyRecorded = await _db.Payments.AnyAsync(p => p.Description == description, cancellationToken);
        if (alreadyRecorded) return;

        var amountMinorUnits = succeeded ? invoice.AmountPaid : invoice.AmountDue;
        if (amountMinorUnits <= 0) return;

        var intentId = invoice.Payments?.Data?.FirstOrDefault()?.Payment?.PaymentIntentId;
        var payment = Payment.Create(
            subscription.CustomerId,
            intentId,
            amountMinorUnits / 100m,
            invoice.Currency ?? _currency,
            description);

        if (succeeded) payment.MarkSucceeded(intentId);
        else payment.MarkFailed(intentId);

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static (DateTimeOffset? Start, DateTimeOffset? End) GetSubscriptionPeriod(Stripe.Subscription stripeSubscription)
    {
        var item = stripeSubscription.Items?.Data?.FirstOrDefault();
        return (FromDateTime(item?.CurrentPeriodStart), FromDateTime(item?.CurrentPeriodEnd));
    }

    private static DateTimeOffset? FromDateTime(DateTime? value) =>
        value.HasValue ? new DateTimeOffset(value.Value) : null;

    private static string? GetMetadata(Dictionary<string, string>? metadata, string key) =>
        metadata is not null && metadata.TryGetValue(key, out var value) ? value : null;

    private static string NormaliseCurrency(string currency) =>
        string.IsNullOrWhiteSpace(currency) ? "usd" : currency.Trim().ToLowerInvariant();

    private static PlanDto MapPlanDto(SubscriptionPlan plan) => new(
        plan.Id,
        plan.Name,
        plan.Slug,
        plan.Description,
        plan.Amount,
        plan.Currency,
        plan.Interval.ToString(),
        plan.IntervalCount,
        plan.Features,
        plan.IsActive);

    private static SubscriptionDto MapSubscriptionDto(DomainSubscription subscription) => new(
        subscription.Id,
        subscription.Plan.Name,
        subscription.Plan.Slug,
        (SubscriptionStatusDto)subscription.Status,
        subscription.CurrentPeriodStart,
        subscription.CurrentPeriodEnd,
        subscription.CancelAtPeriodEnd,
        subscription.CanceledAt,
        subscription.IsActive());

    private static SubscriptionStatus MapStripeStatus(string status) => status switch
    {
        "incomplete" => DomainSubscriptionStatus.Incomplete,
        "incomplete_expired" => DomainSubscriptionStatus.IncompleteExpired,
        "trialing" => DomainSubscriptionStatus.Trialling,
        "active" => DomainSubscriptionStatus.Active,
        "past_due" => DomainSubscriptionStatus.PastDue,
        "canceled" => DomainSubscriptionStatus.Canceled,
        "unpaid" => DomainSubscriptionStatus.Unpaid,
        "paused" => DomainSubscriptionStatus.Paused,
        _ => DomainSubscriptionStatus.Incomplete
    };

    private void RequireStripeKey()
    {
        if (string.IsNullOrWhiteSpace(_secretKey))
            throw new InvalidOperationException("Stripe:SecretKey is not configured.");
    }
}

