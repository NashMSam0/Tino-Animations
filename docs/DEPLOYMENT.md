# Deployment readiness

Updated 9 December 2026. The current stack is Angular, ASP.NET Core 10, EF Core and PostgreSQL. A Supabase Free PostgreSQL project is provisioned with the initial schema and catalogue seeds. The project has a Dockerfile for the API and Vercel SPA routing for the frontend, but no Tino API host, private media volume or Git remote is configured in this checkout.

## Required production shape

| Component | Requirement |
|---|---|
| Frontend | Vercel project rooted at `frontend`; runtime `TINO_API_BASE_URL` in `frontend/public/config.js` points to the API origin. |
| API | Deploy the root `Dockerfile`; set `PORT`, HTTPS origin policy, connection string and production data-protection key persistence. |
| Database | Supabase PostgreSQL project is provisioned. The API uses Npgsql and the separate `Tino.PostgresMigrations` assembly. Set `ConnectionStrings__Tino` in the API host; `Database:AutoMigrate` stays false. |
| Private media | Mount a persistent private volume and set `BookMedia:RootPath`. Upload all full page JPEGs and full text JSON there. The `BookMedia` directory is intentionally excluded from Git. |
| Payments | `Billing:SalesEnabled` defaults to false. Keep it false until the publisher completes merchant onboarding, approves prices/currency/terms and configures a supported payment provider and webhook. |

Vercel needs the exact hosted frontend origin in the API's `Cors:AllowedOrigins`. Production origins must use HTTPS. Account and billing mutations require an allowlisted browser `Origin`; cookies are HTTP-only, secure and cross-site compatible in production.

## Deployment order

1. Link the intended GitHub repository and branch to the Vercel frontend and API host.
2. Configure the Supabase PostgreSQL connection string in the API host's secret manager and provision private persistent media storage. Configure secrets through the hosting dashboards, not Git.
3. Upload private media files. Confirm the service can read them at `BookMedia:RootPath`.
4. Apply the EF Core migrations, including catalogue seeds. Verify `/api/v1/health/ready`.
5. Configure the frontend API origin and the matching API CORS origin. Test account cookies on the deployed HTTPS domains.
6. Test preview pages, full-book denial without an entitlement, and full-book access with an entitlement.
7. After merchant setup and payment/webhook verification, set `Billing:SalesEnabled=true` and publish the approved catalogue.

## Hosting notes

The Supabase Free project currently has 500 MB of database storage, may pause after a week of low activity, has no production SLA and no automatic backups. Review current plan terms and configure an appropriate paid plan, backup strategy and operational monitoring before launch. The frontend and API hosting may have separate charges and limits.

Swagger remains Development-only. Use `/api/v1/health/live` for process health and `/api/v1/health/ready` for database/schema connectivity. Keep database credentials, payment secrets and private media out of source control.

