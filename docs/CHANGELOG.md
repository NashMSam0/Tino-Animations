# Changelog
## 0.1.0 — 16 November 2026
Initial ASP.NET Core backend foundation, Swagger, public catalogue read API, domain validation, SQL migration, health endpoints, tests and living documentation. Database application blocked by execution-environment encryption support. No production release.


## 0.2.0 — 16 November 2026
Added Angular frontend: responsive discovery, search, story details, saved list, text sample reader and learning activity. Added API proxy and labelled fallback content, PWA configuration and portable AOT preview. Standard bundler blocked by environment filesystem access; offline/PWA not verified.

## 0.3.0 - 16 November 2026
Added animation player, 75-second six-scene motion storyboard, captions, narration option, local resume/watchlist, transcript, production brief and local MP4/WebM preview. Six timeline tests passed; Angular AOT and TypeScript passed. Browser playback/seek/persistence checked. Finished character animation remains pending.

## 0.5.0 - 27 November 2026
Added the supplied 17-page *The Debt Deeper Than an Ocean* to the frontend catalogue with all illustrated pages, a composed cover built from the book's own typography and artwork, a two-page free preview, and simulated purchase/membership/admin unlock. Added a reproducible image-build script for the derived assets. Angular AOT preview, TypeScript check and browser verification passed; no backend or real entitlement changed.

## 0.6.0 - 28 November 2026
Added text-only and audio editions for every readable title. Each readable title (*The Last Ordinary Moment*, *The Debt Deeper Than an Ocean*, *In Search of Gold, We Lost Diamonds*) now has a text-only edition at `/read/:slug/text` with a Picture / Text only format toggle, respecting per-title free-preview page limits, and a browser-voiced audio edition at `/audio/:slug` narrated from the same generated text using browser speech synthesis with chapter navigation, voice style/speed selection and transcript. Text is OCR-assisted where extracted from supplied page images and lightly edited, labelled as such; not a verbatim transcription. Angular AOT preview build and TypeScript check passed; browser verified text paging/clamp/format switch/admin unlock and audio switching/playback/chapters with zero console errors.

## 0.7.0-staging - 28 November 2026
On the new `staging` branch, expanded the membership simulation into a three-plan subscription flow: monthly, annual and supporter plans with per-plan pricing, duration and benefits; persisted plan selection; renew/cancel; a current-plan status card; a `Member · Nd` header pill or Subscribe link; and subscribe alternatives on locked detail pages. Cancelling revokes subscription-only access but retains separately purchased demo titles. Angular AOT preview build and TypeScript check passed; browser verified plan rendering, annual start, library unlock, cancellation, locked-detail CTA and zero console errors. No payment, account or server entitlement was added.

## 0.8.0-staging — 29 November 2026
Added the real backend payment/subscription foundation on `staging`: ASP.NET Core Identity cookie accounts, active plan listing from seeded SQL records, Stripe subscription and one-story Checkout Sessions, signed Stripe webhooks, subscription cancellation/reactivation, purchase records and server-side story entitlements. Added billing domain entities, `IBillingService`, EF migration, `docs/database/TinoSchema.sql`, config keys for Stripe secrets, and seven new billing tests (16 tests total). Build passed with zero warnings/errors and Swagger exposed all 16 routes. Live Stripe and SQL verification remain blocked by missing test keys and SQL connectivity; the Angular frontend still uses its local simulation.

## 0.4.0 - 27 November 2026
Added a local, front-end-only administrator preview at `/admin` with configurable demo credentials, an unlocked library/full-book reader, persistent banner and exit action. Documented explicitly as preview not authentication; no backend, payment or entitlement behaviour changed. Angular AOT preview build, TypeScript check and browser flow verification passed.
