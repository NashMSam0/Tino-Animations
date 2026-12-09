# API — implemented endpoints
Base: http://localhost:5199 (Development HTTP profile).
Swagger: /swagger
OpenAPI JSON: /swagger/v1/swagger.json

Account, catalogue, private-media and billing routes are implemented on `staging` and require SQL. Checkout is disabled unless `Billing:SalesEnabled=true`; provider configuration is still pending. Public catalogue metadata and explicitly approved preview pages are intentional.

| Method | Route | Auth | Behaviour |
|---|---|---|---|
| GET | /api/v1/health/live | none | 200 Healthy while API responds; no SQL dependency |
| GET | /api/v1/health/ready | none | 200 if SQL catalogue schema accessible; 503 otherwise |
| GET | /api/v1/stories?page=1&pageSize=20 | none | Published story metadata including `isForSale`, page/pageSize/totalCount |
| GET | /api/v1/stories/{slug} | none | Published story or 404; drafts not disclosed |
| POST | /api/v1/auth/register | none | Create local account, set `tino.auth` cookie, return `{ id, email }` |
| POST | /api/v1/auth/login | none | Password sign-in, set `tino.auth` cookie, return `{ id, email }` |
| POST | /api/v1/auth/logout | cookie | Clear the authentication cookie; 204 |
| GET | /api/v1/auth/me | cookie | Return `{ id, email }` or 401 |
| GET | /api/v1/plans | none | Active subscription plans from SQL |
| POST | /api/v1/checkout | cookie | Create a Stripe subscription Checkout Session |
| POST | /api/v1/checkout/story/{slug} | cookie | Create a one-story checkout only when sales are enabled and the catalogue record is marked for sale; preview-only titles return 409 |
| GET | /api/v1/subscriptions/current | cookie | Latest subscription for the account, or `null` |
| POST | /api/v1/subscriptions/cancel | cookie | Schedule cancellation at period end; 204 or 409 |
| POST | /api/v1/subscriptions/reactivate | cookie | Remove a scheduled cancellation; 204 or 409 |
| GET | /api/v1/entitlements/{slug} | cookie | `{ storyId, slug, hasAccess, reason }` |
| GET | /api/v1/media/{slug}/pages/{pageNumber} | preview pages: none; full pages: entitled cookie | JPEG page; full interiors are streamed only after an entitlement check |
| GET | /api/v1/media/{slug}/text | entitled cookie | Full text edition JSON; 401 when signed out, 403 without access |
| POST | /api/v1/webhooks/stripe | signed | Verify raw body + `Stripe-Signature`, update subscriptions/purchases/payments |

`page`: 1–10000; `pageSize`: 1–100. Invalid pagination returns 400 before a SQL query. Lists use Title then Id for stable ordering. Unexpected API failures return ProblemDetails without connection details.

## Auth and cookies
Identity uses ASP.NET Core Identity users with `RequireUniqueEmail` and failed-login lockout. Sign-in issues an HTTP-only cookie named `tino.auth` (SameSite=Lax in Development; SameSite=None and Secure in Production for the separate frontend/API origins). Configure exact origins in `Cors:AllowedOrigins`; browser account/billing mutations require an allowlisted Origin. Do not put secret keys or private book content in local browser state; call `/api/v1/auth/me` and server media routes instead.

## Checkout contracts
`POST /api/v1/checkout` accepts `{ "planSlug": "annual", "successUrl": "...", "cancelUrl": "..." }`. Both checkout routes return 503 until `Billing:SalesEnabled=true`. URL fields are optional: absolute HTTP(S) values are used, root-relative values are joined to `Stripe:FrontendBaseUrl`, and missing values use safe membership defaults. Once enabled and configured, the response is `{ "checkoutUrl": "...", "sessionId": "..." }`; redirect the browser to `checkoutUrl`.

`POST /api/v1/checkout/story/{slug}` accepts `{ "successUrl": "...", "cancelUrl": "..." }`. The catalogued story's published title and ID are used to create a one-time payment session. The per-story price comes from `Billing:StoryPriceMinorUnits` and `Billing:Currency`.

Plan amounts and story prices are stored in **minor currency units** (cents for `usd`). Seeded staging plans are `monthly` (500), `annual` (5000) and `supporter` (12500).

## Entitlements and webhooks
`GET /api/v1/entitlements/{slug}` returns `hasAccess=true` for an active/trialling subscription with a future period, or for a successfully paid one-story purchase belonging to the signed-in account. Otherwise it returns `false` with a reason. Cancellation does not revoke access immediately when Stripe is configured to cancel at period end.

The webhook endpoint reads the **raw request body** and verifies `Stripe-Signature` with `Stripe:WebhookSecret` before trusting JSON. It handles `checkout.session.completed`, `customer.subscription.updated`, `customer.subscription.deleted`, `invoice.payment_succeeded` and `invoice.payment_failed`. Duplicate invoice/purchase events are skipped where a local record already exists. Configure the Stripe CLI/Dashboard to POST to `/api/v1/webhooks/stripe`.

## Planned contracts
Authorised edition manifests, protected media/asset delivery, reading progress, admin editorial roles and role-protected admin operations. Document and test each before marking it implemented.
