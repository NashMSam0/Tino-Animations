# The African Imagination Library — Launch Readiness

Updated 7 December 2026. This tracks the current repository state on `staging` (`ad22f1a`). A listed item is not complete merely because a demo flow exists.

## Launch gates

| Area | Current state | Work required before public launch |
|---|---|---|
| Storefront | Angular now loads complete titles from the API and checks server entitlements for full-book access. Browser-only purchase unlocks and administrator preview were removed. Cart items remain local; checkout is deliberately disabled until payments are configured. | Connect cart checkout and subscription state after provider selection; finish signed-in library refresh and production UI review. |
| Accounts | ASP.NET Core Identity endpoints exist; Angular account form and cookie-based API client now call register, login, logout and current-user endpoints. API now requires an allowed Origin for browser account/billing mutations and locks accounts after repeated failed logins. | Configure the production frontend origin; add account recovery and verified email; connect purchases and library state; confirm cookie behavior on the deployed domains. |
| Catalogue | SQL migrations seed the two complete owner-supplied books for sale and *In Search of Gold, We Lost Diamonds* as a published preview with sale disabled. Frontend catalogue entries now come from the API. | Apply migrations to production; verify final title metadata and rights; add editorial publishing controls and complete Gold pages before enabling sales. |
| Payments | Backend currently creates Stripe Checkout sessions and handles signed Stripe webhooks. No live keys or live webhook have been configured. | Choose a provider supported for the publisher's merchant country, complete merchant onboarding, implement and test the provider adapter, reconcile successful/failed/refunded events, and configure secrets. |
| Entitlements | Server-side purchase/subscription entitlement logic exists. | Use it for every full-content request. Confirm webhook idempotency and failure/retry behavior against the chosen provider. |
| Book media | Paid interior images and full text JSON are outside the frontend bundle and served by the API only after entitlement checks. Free preview pages and text excerpts remain public. The private `BookMedia` directory is excluded from Git. | Upload private images/text to a persistent production volume or private object storage and configure `BookMedia:RootPath`; verify anonymous, unpaid and entitled access on the deployed API. |
| Story editions | *The Debt Deeper Than an Ocean* has 17 supplied pages; *The Last Ordinary Moment* has 21 pages; *In Search of Gold, We Lost Diamonds* has only page 1. | Obtain/confirm publication rights, final text, print/digital metadata and complete pages for any title offered for sale. Do not sell the incomplete Gold title as a full book. |
| Audio and animation | Audio previews use browser speech synthesis; full text narration loads only after a server entitlement check. Animation remains a storyboard/animatic and preview. | Produce and approve recorded narration and completed animation before advertising them as finished editions. |
| Database | Supabase PostgreSQL Free project is provisioned in `eu-west-1`; the PostgreSQL EF migrations are applied, all 14 app tables have RLS enabled, and the three catalogue stories and three subscription plans are present. | Connect the API host with a private connection string; review free-plan pause, SLA and backup limits before launch. |
| Hosting | Dockerfile and environment-based API port support exist. The repository has no configured Git remote in this checkout. | Confirm the actual Vercel project and API host, link the intended GitHub repository/branch, configure custom domains and HTTPS, environment secrets, deployment checks and rollback. |
| Operations | Liveness and database readiness endpoints exist. | Add error monitoring, payment reconciliation alerts, privacy/terms/refund policies, support contact, backup checks and incident ownership. |

## First implementation sequence

1. Confirm merchant country and payment provider onboarding. Stripe's published country list does not currently include Zimbabwe; Paynow documents card and mobile-money acceptance and settlement to Zimbabwean bank accounts. Provider availability and merchant approval must be confirmed directly before selecting production payment code.
2. Connect Angular to account, catalogue, checkout, subscription and entitlement APIs; make all access decisions server-side.
3. Protect full book media and leave only explicitly approved previews public.
4. Connect the provisioned Supabase database to the API host through secret settings, deploy staging, and complete payment/webhook and recovery checks.
5. Approve book rights/content, recorded audio, animation, pricing, customer policies and launch copy; then publish production.

## Configuration needed from the publisher

- Confirm the business/merchant country and the payment account/provider that has approved the publisher.
- Confirm the production frontend and API hostnames and the Vercel project/repository connection.
- Supply production secrets only through the hosting provider's secret manager, never in Git or chat.
- Approve prices, currency, subscription renewal/cancellation terms, preview pages, and the titles allowed for sale.
- Provide business contact details and the privacy, refund and terms text to display at checkout.

## Provider research

- Stripe's official global availability page lists its supported countries/regions and does not list Zimbabwe: <https://stripe.com/global>.
- Paynow's official developer hub documents e-commerce integrations: <https://developers.paynow.co.zw/>.
- Paynow's merchant information describes card/mobile-money methods and settlement to a Zimbabwean bank account: <https://www.paynow.co.zw/Home/MerchantTutorial>.
