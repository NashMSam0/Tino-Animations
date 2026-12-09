using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tino.Domain;
using Tino.Domain.Billing;

namespace Tino.Infrastructure;

public sealed class TinoDbContext(DbContextOptions<TinoDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Story> Stories => Set<Story>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Keep Identity credentials outside Supabase's exposed public schema.
        modelBuilder.Entity<IdentityUser>().ToTable("AspNetUsers", "identity");
        modelBuilder.Entity<IdentityRole>().ToTable("AspNetRoles", "identity");
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims", "identity");
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins", "identity");
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles", "identity");
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens", "identity");
        modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims", "identity");

        var story = modelBuilder.Entity<Story>();
        story.ToTable("Stories", "catalogue");
        story.HasKey(x => x.Id);
        story.Property(x => x.Title).HasMaxLength(200).IsRequired();
        story.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        story.HasIndex(x => x.Slug).IsUnique();
        story.Property(x => x.Synopsis).HasMaxLength(4000).IsRequired();
        story.Property(x => x.IsForSale).IsRequired();
        story.HasIndex(x => new { x.IsPublished, x.Title, x.Id });
        story.HasData(
            new
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1"),
                Title = "The Last Ordinary Moment",
                Slug = "if-only-i-had-known",
                Synopsis = "A journey back home. A family finding its way to forgiveness. And a reminder that the stories we inherit can change the lives we build.",
                IsPublished = true,
                IsForSale = true,
                CreatedAt = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero)
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2"),
                Title = "The Debt Deeper Than an Ocean",
                Slug = "the-debt-deeper-than-an-ocean",
                Synopsis = "An illustrated story about Tawanda, a boy who learns that gratitude is a way of life: honouring parents, kindness, honesty and the quiet sacrifices that carry a family forward.",
                IsPublished = true,
                IsForSale = true,
                CreatedAt = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero)
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3"),
                Title = "In Search of Gold, We Lost Diamonds",
                Slug = "in-search-of-gold-we-lost-diamonds",
                Synopsis = "A peaceful village leaves home in pursuit of gold, only to discover that wealth can cost time with family, friendships, peace and the simple blessings that made life happy.",
                IsPublished = true,
                IsForSale = false,
                CreatedAt = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero)
            });

        var plan = modelBuilder.Entity<SubscriptionPlan>();
        plan.ToTable("SubscriptionPlans", "billing");
        plan.HasKey(x => x.Id);
        plan.Property(x => x.Name).HasMaxLength(200).IsRequired();
        plan.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        plan.HasIndex(x => x.Slug).IsUnique();
        plan.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        plan.Property(x => x.Amount).HasColumnType("decimal(18,2)").IsRequired();
        plan.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        plan.Property(x => x.Interval).HasConversion<string>().HasMaxLength(20).IsRequired();
        plan.Property(x => x.IntervalCount).IsRequired();
        plan.Property(x => x.IsActive).IsRequired();
        plan.Property(x => x.CreatedAt).IsRequired();
        plan.HasData(
            new SubscriptionPlanSeed(
                Guid.Parse("11111111-1111-4111-8111-111111111111"),
                "Story Circle Monthly",
                "monthly",
                "Unlimited catalogue access for one month.",
                500m,
                "usd",
                BillingInterval.Month,
                1,
                new[] { "Read full illustrated books", "Text-only and audio editions", "Cancel any time" },
                true,
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            new SubscriptionPlanSeed(
                Guid.Parse("22222222-2222-4222-8222-222222222222"),
                "Story Circle Annual",
                "annual",
                "Unlimited catalogue access for one year. Two months free compared with monthly.",
                5000m,
                "usd",
                BillingInterval.Year,
                1,
                new[] { "Read full illustrated books", "Text-only and audio editions", "Annual savings", "Cancel any time" },
                true,
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            new SubscriptionPlanSeed(
                Guid.Parse("33333333-3333-4333-8333-333333333333"),
                "Library Supporter",
                "supporter",
                "One year of access plus early looks at upcoming titles in the demo.",
                12500m,
                "usd",
                BillingInterval.Year,
                1,
                new[] { "Read full illustrated books", "Text-only and audio editions", "Early demo-title previews", "Supports the library" },
                true,
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));

        var customer = modelBuilder.Entity<Customer>();
        customer.ToTable("Customers", "billing");
        customer.HasKey(x => x.Id);
        customer.Property(x => x.ExternalUserId).HasMaxLength(200).IsRequired();
        customer.HasIndex(x => x.ExternalUserId).IsUnique();
        customer.Property(x => x.StripeCustomerId).HasMaxLength(200);
        customer.Property(x => x.Email).HasMaxLength(300).IsRequired();
        customer.Property(x => x.CreatedAt).IsRequired();
        customer.HasMany(x => x.Subscriptions).WithOne(x => x.Customer).HasForeignKey(x => x.CustomerId);

        var subscription = modelBuilder.Entity<Subscription>();
        subscription.ToTable("Subscriptions", "billing");
        subscription.HasKey(x => x.Id);
        subscription.Property(x => x.StripeSubscriptionId).HasMaxLength(200);
        subscription.Property(x => x.Status).HasConversion<string>().HasMaxLength(50).IsRequired();
        subscription.Property(x => x.CancelAtPeriodEnd).IsRequired();
        subscription.Property(x => x.CreatedAt).IsRequired();
    #^¹ï[h‘éì¶»§q«^tˆ°4(€€€€€€€€€€€€€€€€€€€€€€€€€€€Må¹½ÁÍ¥Ì€ô€‰Á•…•™Õ°Ù¥±±…”±•…Ù•Ì¡½µ”¥¸ÁÕÉÍÕ¥Ğ½˜½±°½¹±äÑ¼‘¥Í½Ù•ÈÑ¡…Ğİ•…±Ñ …¸½ÍĞÑ¥µ”İ¥Ñ ™…µ¥±ä°™É¥•¹‘Í¡¥ÁÌ°Á•…”…¹Ñ¡”Í¥µÁ±”‰±•ÍÍ¥¹ÌÑ¡…Ğµ…‘”±¥™”¡…ÁÁä¸ˆ°4(€€€€€€€€€€€€€€€€€€€€€€€€€€€Q¥Ñ±”€ô€‰%¸M•…É ½˜½±°]”1½ÍĞ¥…µ½¹‘Ìˆ4(€€€€€€€€€€€€€€€€€€€€€€€ô¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåI½±•±…¥´ñÍÑÉ¥¹œøˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåI½±”ˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰I½±•%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•É±…¥´ñÍÑÉ¥¹œøˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•Èˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰UÍ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•É1½¥¸ñÍÑÉ¥¹œøˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•Èˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰UÍ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•ÉI½±”ñÍÑÉ¥¹œøˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåI½±”ˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰I½±•%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•Èˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰UÍ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•ÉQ½­•¸ñÍÑÉ¥¹œøˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰5¥É½Í½™Ğ¹ÍÁ9•Ñ½É”¹%‘•¹Ñ¥Ñä¹%‘•¹Ñ¥ÑåUÍ•Èˆ°¹Õ±°¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰UÍ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹A…åµ•¹Ğˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹ÕÍÑ½µ•Èˆ°€‰ÕÍÑ½µ•Èˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰ÕÍÑ½µ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹9…Ù¥…Ñ¥½¸ ‰ÕÍÑ½µ•Èˆ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹AÕÉ¡…Í”ˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹ÕÍÑ½µ•Èˆ°€‰ÕÍÑ½µ•Èˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰ÕÍÑ½µ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹9…Ù¥…Ñ¥½¸ ‰ÕÍÑ½µ•Èˆ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹MÕ‰ÍÉ¥ÁÑ¥½¸ˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹ÕÍÑ½µ•Èˆ°€‰ÕÍÑ½µ•Èˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ‰MÕ‰ÍÉ¥ÁÑ¥½¹Ìˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰ÕÍÑ½µ•É%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹!…Í=¹” ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹MÕ‰ÍÉ¥ÁÑ¥½¹A±…¸ˆ°€‰A±…¸ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹]¥Ñ¡5…¹ä ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹!…Í½É•¥¹-•ä ‰A±…¹%ˆ¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹=¹•±•Ñ”¡•±•Ñ•	•¡…Ù¥½È¹…Í…‘”¤4(€€€€€€€€€€€€€€€€€€€€€€€€¹%ÍI•ÅÕ¥É• ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹9…Ù¥…Ñ¥½¸ ‰ÕÍÑ½µ•Èˆ¤ì4(4(€€€€€€€€€€€€€€€€€€€ˆ¹9…Ù¥…Ñ¥½¸ ‰A±…¸ˆ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(4(€€€€€€€€€€€µ½‘•±	Õ¥±‘•È¹¹Ñ¥Ñä ‰Q¥¹¼¹½µ…¥¸¹	¥±±¥¹œ¹ÕÍÑ½µ•Èˆ°ˆ€ôø4(€€€€€€€€€€€€€€€ì4(€€€€€€€€€€€€€€€€€€€ˆ¹9…Ù¥…Ñ¥½¸ ‰MÕ‰ÍÉ¥ÁÑ¥½¹Ìˆ¤ì4(€€€€€€€€€€€€€€€ô¤ì4(ÁÉ…µ„İ…É¹¥¹œÉ•ÍÑ½É”€ØÄÈ°€ØÄà4(€€€€€€€ô4(€€€ô4)ô4(