# Database
## Implemented
EF Core context: `Tino.Infrastructure.TinoDbContext`, now derived from `IdentityDbContext<IdentityUser>`.
Migrations:
- `InitialCatalogue` — `catalogue.Stories` and model snapshot.
- `AddBillingIdentityAndPurchases` — ASP.NET Identity tables, billing tables and seeded subscription plans.

Target development database: `Tino_Development` on localhost (configurable via `ConnectionStrings__Tino`).

`catalogue.Stories`:
- Id: uniqueidentifier, primary key.
- Title: nvarchar(200), required.
- Slug: nvarchar(200), required, unique.
- Synopsis: nvarchar(4000), required.
- IsPublished: bit; new domain stories are drafts.
- CreatedAt: datetimeoffset, UTC.
- Composite lookup index: IsPublished, Title, Id.

Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserClaims`, `AspNetUserRoles`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`) store local accounts and roles. `Customer.ExternalUserId` holds the Identity user ID; no payment card data is stored in SQL.

Billing schema:
- `billing.SubscriptionPlans`: active plans with slug, description, amount (minor currency units), currency, interval, features JSON, IsActive, CreatedAt. Seeded slugs: `monthly`, `annual`, `supporter`.
- `billing.Customers`: one row per Identity user with optional `StripeCustomerId` and email. ExternalUserId is unique.
- `billing.Subscriptions`: plan/customer, Stripe subscription ID, status, current period, `CancelAtPeriodEnd`, `CanceledAt`.
- `billing.Purchases`: one-story Stripe payment records with story ID/slug, payment intent, amount, currency and status.
- `billing.Payments`: Stripe invoice/payment history linked to a customer.

Enums are stored as short strings (`Active`, `Canceled`, `Succeeded`, etc.) and `Features` is a JSON primitive collection. Money uses `decimal(18,2)`; all timestamps are UTC `datetimeoffset`.

## Commands
Build before invoking scripts/Invoke-Ef.ps1. It uses the cached EF Tools 10.0.14 runner if available, otherwise the pinned local dotnet-ef tool.
```powershell
dotnet tool restore
dotnet ef migrations add NAME --project backend/src/Tino.Infrastructure/Tino.Infrastructure.csproj --startup-project backend/src/Tino.Api/Tino.Api.csproj --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project backend/src/Tino.Infrastructure/Tino.Infrastructure.csproj --startup-project backend/src/Tino.Api/Tino.Api.csproj --output docs/database/TinoSchema.sql
scripts/Invoke-Ef.ps1 database update
```
By default the API does not migrate at startup. `Database__AutoMigrate=true` enables opt-in startup migration for disposable local databases only. `docs/database/TinoSchema.sql` is the reviewed idempotent full schema; `docs/database/InitialCatalogue.sql` is the older catalogue-only script.

## Current limitation
 Applying either migration failed in this execution environment before a successful connection: the SQL client reports that the server requires encryption support unavailable here. No successful database creation/application is claimed. Do not weaken server encryption; verify the intended instance through normal SSMS/terminal access and apply `TinoSchema.sql` there.

## Future entities
StoryContributor/Creator; RightsAgreement; Edition; Chapter; BookPage; AudioTrack; VideoEpisode; MediaAsset; richer Order/OrderItem/ProductPrice modelling; payment event audit; ReadingProgress/PlaybackProgress; Bookmark; LearningResource; AuditLog.

A story is the work, an edition is a language/format/version, a product defines sale contents and an entitlement grants access. Snapshot order prices/currencies and included editions. Enforce unique provider event IDs, foreign keys, bounded strings, decimal money, UTC times and optimistic concurrency. Store files outside SQL. Preserve financial and rights history.
