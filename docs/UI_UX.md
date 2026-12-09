# Frontend implementation — 16 November 2026
Visual system: cream background, burgundy actions, gold accents, editorial serif headings and system sans-serif body. Original landscape SVG and decorative book covers. Responsive layouts at 900px and 600px; visible keyboard focus, skip link, accessible control names and reduced-motion support.

Routes:
- / — discovery and four divisions
- /explore — title/theme/keyword search
- /story/:slug — details, availability, save
- /library — locally saved reading list
- /read/:slug — illustrated reader (picture edition) with per-title preview limits
- /read/:slug/text — text-only reader edition with per-title preview limits
- /audio — audio book selector
- /audio/:slug — browser-narrated audio edition for a title
- /animation — playable motion storyboard (symbolic SVG/CSS, not recorded animation)
- /learning — sample family discussion activity
- /admin — clearly labelled local administrator preview sign-in (demo gate, not authentication)

Reader supports previous/next, arrow-key navigation when not editing/focusing a control, two font sizes, a Picture / Text only format toggle, and browser-local position. *The Last Ordinary Moment* offers a two-page text preview plus 21 unlocked page images; *The Debt Deeper Than an Ocean* offers a two-page illustrated preview plus all 17 supplied page images; *In Search of Gold, We Lost Diamonds* offers one supplied page. All readable titles also have a text-only edition and a browser-voiced audio edition driven by the same generated text. Both respect per-title page limits. Library saves are distinct from purchases. Simulated checkout, membership and the `/admin` preview gate are browser-local only in the current frontend; the staging backend now provides real account/payment/entitlement APIs but the UI is not wired to them yet, and no protected playback exists. The admin gate shows a persistent banner, a visible exit action and explicit demo-only warnings, and never claims pages that were never supplied.

API integration uses /api/v1/stories with a timeout and sample fallback; no fabricated live success. Backend unavailable message is in the collection status. Development proxy keeps browser requests same-origin.

PWA manifest/service-worker config exists for standard production builds. The tested portable AOT preview does not register a worker; offline reading is not claimed. The browser preview was inspected at a narrow mobile width. Wider layouts remain defined by CSS but require additional visual QA.

