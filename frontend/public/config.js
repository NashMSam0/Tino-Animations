// The production frontend proxies /api through its own origin for sign-in cookies.
// Override TINO_API_BASE_URL for local frontend and API servers on different ports.
window.TINO_API_BASE_URL = window.TINO_API_BASE_URL ?? '';
