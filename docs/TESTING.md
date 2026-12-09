# Validation - 16 November 2026
## Commands
dotnet build Tino.sln --no-restore
dotnet test Tino.sln --no-restore
Start API, then run scripts/Test-Smoke.ps1.

## Verified
- Solution builds with zero warnings/errors.
- Nine automated tests pass: draft defaults/normalisation, four invalid slug cases, publication/archive behaviour, missing catalogue 404, SQL model uniqueness/length constraints, pagination bounds.
- Swagger UI responds 200; OpenAPI includes all four implemented paths.
- Liveness succeeds; invalid pagination returns 400.

Tests inspect the SQL model without connecting. They are not SQL-backed integration tests. scripts/Test-Smoke.ps1 explicitly warns when readiness returns 503.

## Backend account/billing checks - 29 November 2026 (staging)
`dotnet restore Tino.sln -p:NuGetAudit=false`, `dotnet build Tino.sln --no-restore` (0 warnings/errors), and `dotnet test Tino.sln --no-restore` passed: 16/16 tests, including seven new billing/domain tests for active periods, scheduled cancellation, reactivation, full cancellation, expired periods, succeeded purchases and invalid plan slugs. A Development API smoke check fetched `/swagger/v1/swagger.json` and confirmed all 16 routes: catalogue (2), health (2), auth (4), plans (1), checkout (2), subscriptions (3), entitlements (1) and Stripe webhooks (1). No Stripe API call, webhook signature verification or SQL migration/application was exercised because no test keys or working SQL instance were available.

Configuration-only checks performed: `appsettings.json` contains empty Stripe keys and explicit local CORS origin; secrets are expected from environment variables/user secrets. The generated EF migration includes Identity tables, billing tables and three seeded plans; `docs/database/TinoSchema.sql` was regenerated idempotently.

## Blocked / pending
Applying migration, SQL-backed catalogue integration, account isolation and Stripe Checkout/webhook round-trips require a working SQL connection and Stripe test keys. SQL failed in this execution environment on encryption support; Stripe credentials were not supplied.
Network NuGet audit was unavailable; offline restore used NuGetAudit=false only for that invocation. Normal connected restore/audit remains required before release.
## Frontend checks - 28 November 2026
From `frontend/`: `npm run check` (TypeScript) and `npm run build:preview` (Angular AOT portable preview) passed with no errors. Browser preview at http://127.0.0.1:4200 checked routes, search, saves, reader paging, audio and animation controls in earlier milestones.

Text-only reader verified on 28 November 2026: `/read/the-debt-deeper-than-ocean/text` loads pages 1-17, free preview clamps at page 2 for locked titles, Picture  Text only format toggle switches view without losing place, Next disables at page 17, admin unlock opens all pages, `/read/in-search-of-gold-we-lost-diamonds` shows page 1 of 1 supplied page with honest admin/non-admin note; no console errors.

Audio verified on 28 November 2026: `/audio` and `/audio/:slug` load all three books, book switching preserves position per title, chapter navigation works, Play/Pause advances narration passages, voice style/speed selectors work, transcript shows narration text; no console errors. Audio uses browser speech synthesis; no recorded studio narration is included.

Subscription flow verified on 28 November 2026 on `staging`: `/membership` renders three plans with prices and benefit lists; starting the annual plan shows the current-plan status card, 365-day expiry, a `Member � 365d` header pill and a `Renew this plan` button; `tino.subscriptionPlan` and `tino.subscription` are written to localStorage; the library shows all three supplied titles while active; cancelling removes the status card and header pill, clears both subscription keys, revokes subscription-only access and keeps the previously purchased `debt-ocean` unlocked; locked detail pages show a subscribe alternative; no console errors. This is a browser-local demo simulation, not a payment or entitlement test.

Administrator preview was verified on 27 November 2026: rejecting wrong credentials, accepting the demo credentials and redirecting to the library, showing all three supplied titles as unlocked, opening the full 21-page illustrated reader without a purchase, persisting after reload, and clearing access on exit (library count returns to zero). No console errors were observed. This only verifies a local demo gate; it is not an authentication or entitlement test.

The Debt Deeper Than an Ocean was also verified on 27 November 2026: composed cover and all 17 derived page images load, free preview stops at page 2, add-to-cart and simulated checkout unlock the full reader, admin preview opens it too, and Next disables at page 17 with no console errors.

Real backend identity/payment services exist on `staging` but are not end-to-end verified; protected media, frontend-to-billing integration, production PWA/offline behaviour and accessibility audits remain pending.

Future tests: draft exclusion against real SQL, unique slug enforcement, migrations on fresh database; register/login/logout/me with real SQL; checkout redirect with Stripe test keys; signed/idempotent webhooks using Stripe CLI fixtures; account isolation and entitlement isolation; offline restart/eviction/account switching; captions and keyboard; backup restore.


