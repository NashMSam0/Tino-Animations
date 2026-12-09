# Tino Angular frontend

The storefront is an Angular application. Run it from this directory:

```powershell
npm ci
npm start
```

Open `http://127.0.0.1:4200`. The development server proxies `/api` requests to the ASP.NET Core API on port 5199. `npm run build` creates the production bundle.

## Current commerce behavior

- The catalogue contains the supplied books. *The Last Ordinary Moment* and *The Debt Deeper Than an Ocean* are complete; *In Search of Gold, We Lost Diamonds* is a one-page preview.
- The cart only stores selected titles in this browser. It does not charge or unlock books.
- Checkout and subscription activation are unavailable until a payment provider and production account services are configured.
- Full book text, images and audio require an authenticated server entitlement. The browser does not grant access from local storage.
- Public previews remain available.

## Reading, audio and animation

Reading progress and saved titles are stored locally. Audio currently uses browser speech synthesis. The animation page is a timed storyboard/animatic; finished animated episodes and recorded narration still need to be produced.

## Deployment

Set `TINO_API_BASE_URL` in `frontend/public/config.js` to the production API origin. The frontend alone is not a production bookstore: deploy the API, database and private book media separately, and verify the production domains and account flow before enabling checkout.
