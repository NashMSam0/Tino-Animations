# Tino - African Stories
ASP.NET Core 10 backend for an Angular PWA covering books, audio, animation and learning.

## Status
Launch work is tracked in [docs/LAUNCH_READINESS.md](docs/LAUNCH_READINESS.md), including remaining production setup.

Implemented: Angular PWA experience, audio narration, animated story pages, ASP.NET Core API foundation, Swagger/OpenAPI (development only), liveness/readiness, published catalogue endpoints, SQL Server EF model and migrations. Every readable title has a text-only edition alongside its illustrated reader, and a browser-voiced audio edition driven by the same text. The supplied 17-page book *The Debt Deeper Than an Ocean* is a real illustrated catalogue title with its own composed cover, free preview and full reader.

The backend has ASP.NET Core Identity cookie accounts, subscription and purchase records, entitlement checks and a Stripe Checkout adapter. The Angular account page calls Identity, the catalogue reads published stories from PostgreSQL, and full interior pages are streamed by an entitlement-protected API. Checkout stays disabled until the publisher chooses and configures a production payment provider. See [API](docs/API.md), [testing](docs/TESTING.md) and [launch readiness](docs/LAUNCH_READINESS.md) for current status.
Production API startup requires explicit HTTPS frontend origins, and account/billing mutations validate the browser Origin. Supabase PostgreSQL is provisioned with RLS enabled and the initial catalogue entries seeded. The API host is deployed; its private database connection secret and first administrator enrollment remain to be configured.
See [deployment setup](docs/DEPLOYMENT.md) and [administrator setup](docs/ADMIN_ACCOUNT_SETUP.md).

## Quick start (PowerShell from this folder)
Prerequisites: .NET SDK 10.0.401 (or compatible patch), SQL Server and optional SSMS.
```powershell
dotnet restore Tino.sln --locked-mode
dotnet tool restore
dotnet build Tino.sln --no-restore
dotnet test Tino.sln --no-restore
dotnet run --project backend/src/Tino.Api --no-build --launch-profile http
```
Open http://localhost:5199/swagger. The development HTTP profile is loopback-only. Swagger now exposes catalogue, account, plan, checkout, subscription, entitlement and Stripe webhook routes; protected routes still need a signed-in cookie account and working SQL. Use HTTPS outside loopback.

## SQL Server
Development configuration targets localhost / Tino_Development with Windows authentication. Override without committing secrets:
```powershell
$env:ConnectionStrings__Tino = 'Server=YOUR_INSTANCE;Database=Tino_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
.\scripts\Invoke-Ef.ps1 database update
```
TrustServerCertificate=True is local-development-only; production requires a trusted certificate. Do not disable server encryption to work around the current execution-environment issue. Connect through SSMS under your normal Windows account to confirm the intended instance, then run the migration in a normal terminal. No existing unrelated database should be used.

The application does not automatically migrate by default. Set `Database__AutoMigrate=true` only for a disposable local database if you deliberately want startup migration; otherwise apply `docs/database/TinoSchema.sql` in SSMS or use `scripts/Invoke-Ef.ps1 database update`. The SQL script is idempotent and can be reviewed against the intended, separately created database. Do not apply both approaches to different target databases accidentally.

## Billing configuration (staging)
Never commit Stripe keys. Supply test values through environment variables or .NET user secrets:
```powershell
$env:Stripe__SecretKey = 'sk_test_...'
$env:Stripe__PublishableKey = 'pk_test_...'
$env:Stripe__WebhookSecret = 'whsec_...'
$env:Stripe__FrontendBaseUrl = 'http://127.0.0.1:4200'
$env:Billing__Currency = 'usd'
$env:Billing__StoryPriceMinorUnits = '199'
```
Stripe subscription plan prices are seeded by the migration in minor currency units. `Stripe:PublishableKey` is reserved for the later frontend integration; the backend only uses the secret and webhook keys.

## Restricted/offline restore used during this session
```powershell
dotnet restore Tino.sln --source "$env:USERPROFILE\.nuget\packages" -p:NuGetAudit=false
dotnet build Tino.sln --no-restore
```
This requires the same cached packages and is not a replacement for normal restore. NuGet network access was blocked. Vulnerability auditing was not performed; re-run normal restore/audit when network access is available. Package lock files are committed inputs for reproducibility.

## Documentation
- [Product plan](docs/PROJECT_PLAN.md)
- [Architecture and decisions](docs/ARCHITECTURE.md)
- [Database](docs/DATABASE.md)
- [API](docs/API.md)
- [Testing](docs/TESTING.md)
- [Progress](docs/PROGRESS.md)
- [Changelog](docs/CHANGELOG.md)

## Working agreement
Each meaningful code change updates relevant docs and progress. Record actual test results, separate implemented features from planned features, and document unresolved blockers. Next milestone: supply Stripe test/webhook keys and a working SQL instance, apply the billing migration, verify signed webhooks end to end, then wire the Angular membership flow to the new API before promoting `staging` to `main`.


## Angular frontend (added)
The frontend is now implemented in frontend/. See frontend/README.md and docs/UI_UX.md.
From frontend, run npm ci then npm start normally. In this restricted environment, npm run build:preview then npm run preview runs the Angular AOT preview at http://127.0.0.1:4200.
The earlier backend-only status describes the initial milestone; frontend progress is now tracked in docs/PROGRESS.md. Backend account/payment/entitlement services exist on `staging`; frontend integration and protected media remain pending.

## Animation milestone
The /animation page now has a playable motion storyboard and local video preview. See docs/ANIMATION.md and docs/ANIMATION_PRODUCTION.md.
For an optimised production build, run `npm ci` and `npm run build` in `frontend/`. The output is `frontend/dist/tino/browser`.

## Administrator setup
The first administrator is created through the one-time server-side bootstrap endpoint after the API has a private PostgreSQL connection. The endpoint remains disabled unless temporary setup secrets are configured on the API host.

The supplied PDF is not committed; only derived web images live under `frontend/public/books/debt-deeper-than-ocean/`. `scripts/build-debt-book.py` reproduces the 17 page images and cover from the owner's PDF using PyMuPDF and Pillow. The PDF had no cover page, so the catalogue cover was composed from its own title typography and illustration.


