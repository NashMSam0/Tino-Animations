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
                        ProductData = new SessionLineItemPriceDataS]÷ÛËh‘éì¶»§q«^t PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StripeSubscriptionId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CurrentPeriodStart = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CurrentPeriodEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelAtPeriodEnd = table.Column<bool>(type: "bit", nullable: false),
                    CanceledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Subscriptions_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "billing",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Subscriptions_SubscriptionPlans_PlanId",
                        column: x => x.PlanId,
                        principalSchema: "billing",
                        principalTable: "SubscriptionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "billing",
                table: "SubscriptionPlans",
                columns: new[] { "Id", "Amount", "CreatedAt", "Currency", "Description", "Features", "Interval", "IntervalCount", "IsActive", "Name", "Slug" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-4111-8111-111111111111"), 500m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "usd", "Unlimited catalogue access for one month.", "[\"Read full illustrated books\",\"Text-only and audio editions\",\"Cancel any time\"]", "Month", 1, true, "Story Circle Monthly", "monthly" },
                    { new Guid("22222222-2222-4222-8222-222222222222"), 5000m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "usd", "Unlimited catalogue access for one year. Two months free compared with monthly.", "[\"Read full illustrated books\",\"Text-only and audio editions\",\"Annual savings\",\"Cancel any time\"]", "Year", 1, true, "Story Circle Annual", "annual" },
                    { new Guid("33333333-3333-4333-8333-333333333333"), 12500m, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "usd", "One year of access plus early looks at upcoming titles in the demo.", "[\"Read full illustrated books\",\"Text-only and audio editions\",\"Early demo-title previews\",\"Supports the library\"]", "Year", 1, true, "Library Supporter", "supporter" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_ExternalUserId",
                schema: "billing",
                table: "Customers",
                column: "ExternalUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_CustomerId",
                schema: "billing",
                table: "Payments",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_CustomerId_StoryId",
                schema: "billing",
                table: "Purchases",
                columns: new[] { "CustomerId", "StoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlans_Slug",
                schema: "billing",
                table: "SubscriptionPlans",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_CustomerId",
                schema: "billing",
                table: "Subscriptions",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_PlanId",
                schema: "billing",
                table: "Subscriptions",
                column: "PlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Payments",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "Purchases",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "Subscriptions",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Customers",
                schema: "billing");

            migrationBuilder.DropTable(
                name: "SubscriptionPlans",
                schema: "billing");
        }
    }
}
