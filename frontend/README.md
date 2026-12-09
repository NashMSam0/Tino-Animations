# Tino Angular frontend

Angular storefront for The African Imagination Library.

## Run locally

From this directory:

```powershell
npm ci
npm start
```

Open `http://127.0.0.1:4200`. The development server proxies `/api` requests to the ASP.NET Core API on port 5199. Build with `npm run build`.

## Store status

- The catalogue and free previews are available.
- The cart stores selected titles in this browser.
- Checkout and subscription activation are unavailable until billing is configured.
- No browser-side action grants full-book access.
- Full-book access must come from the server after a verified purchase or active subscription.
- The animation page is a timed storyboard/animatic; finished animated episodes and recorded narration remain to be produced.

Set `TINO_API_BASE_URL` in `frontend/public/config.js` to the deployed API origin. The frontend alone is not a complete production bookstore; the API, database and private book media must also be deployed.
