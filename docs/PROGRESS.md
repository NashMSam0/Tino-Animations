# Progress
Updated 16 November 2026.

## Backend
ASP.NET Core, Swagger, public catalogue and health API, SQL model/migration, nine previously passing tests.
SQL migration application remains blocked by execution-environment encryption support.

## Frontend
Angular discovery/search/details, local reading list, two-page text excerpt, learning prompt.
Animation now has a dedicated player and six-scene, 75-second motion storyboard, captions, optional browser narration, local resume/watchlist, and a browser-only local video preview.
Production brief, narration and captions are included.

## Verification
Angular AOT preview and TypeScript checks passed.
Six animation timeline tests passed.
Browser checked playback/pause/seek, captions, watchlist persistence, resume after reload, end and restart.
Production CLI bundling and full offline/PWA verification remain blocked/pending.

## Next
Character animation and recorded soundtrack for the pilot; protected media pipeline; SQL connection and real server-side Identity/roles to replace the demo admin gate; purchases and real edition content.
The current animatic is not a finished film or MP4. No cloud publishing, purchases or playable commercial catalogue has been implemented.


## 17 November 2026
Improved animatic staging and synchronised visual motion to playback time. Angular preview build and seven timeline tests passed. Updated preview running at http://127.0.0.1:4200/animation. Scene selection and desktop staging checked in browser. No ZIP packaging performed.

Audio section now includes a 19-passage narrated adaptation spanning chapters 1â€“4, chapter/passages navigation, browser voice and rate selection, transcript display, and local resume position. Angular AOT preview build passed; audio page and playback control rendered in browser.

## 27 November 2026
Added the supplied 17-page *The Debt Deeper Than an Ocean* as a full illustrated catalogue title: 17 rendered page images, a composed cover made from the book's own title typography and artwork, a two-page free preview, demo purchase/membership unlock and admin access. `scripts/build-debt-book.py` reproduces the derived images from the owner's PDF; the PDF is not committed. Angular AOT preview build and TypeScript check passed. Browser checked the cover, detail page, free preview clamp, cart/checkout unlock, all 17 pages and zero console errors.

Added a clearly labelled administrator preview page at `/admin` with demo credentials from `public/config.js` (defaults `admin` / `preview`). It stores a local `tino.admin` flag and makes every supplied title unlocked in the library and reader without a simulated purchase, including the full 21-page illustrated book. Added a persistent admin banner, exit action, and honest admin messages on titles whose pages were never supplied. This is a front-end preview gate only, not authentication. Angular AOT preview build and TypeScript check passed. Browser tested wrong credentials, correct sign-in redirect, three unlocked titles, full-book reader, reload persistence, exit clearing access, and zero console errors. No backend Identity or real entitlement was added.

## 28 November 2026
Added text-only and audio editions for every readable title (*The Last Ordinary Moment*, *The Debt Deeper Than an Ocean*, *In Search of Gold, We Lost Diamonds*). Generated `frontend/src/book-text.generated.ts` via `scripts/build-book-text.py` with 21 Tawanda pages, 17 debt pages and 1 gold page (OCR-assisted and lightly edited, labelled as such). Added `hasText`/`hasAudio`/`hasPictures`/`textBook` helpers and `setMode`/`syncMode`/`textPage`/`move`/`minPage`/`maxPage`/`previewNumber`/`goldNote` to the store in `main.ts`. Reader routes now support `/read/:slug/:format` with a Picture / Text only format toggle in `experience.html`, preserving per-title free-preview page limits. Added `/audio/:slug` audio-book selector and routes in `audio.ts`/`audio.html`/`audio.css`, narrating generated text with browser speech synthesis (chapter navigation, voice style/speed, transcript, saved position). Added CSS for format tabs and audio book tabs. Angular AOT preview build and TypeScript check passed. Browser verified: text reader paging/clamp/format switch/admin unlock for debt and gold titles; audio book switching, Play/Pause, chapters, voice/speed, transcript; zero console errors.

### Staging branch â€” subscription feature
Initialized git history with a baseline `main` commit and created a `staging` branch for development. On `staging`, expanded the existing membership simulation into a three-plan subscription flow: monthly, annual and supporter plans in `main.ts` with per-plan price, duration and benefits; `simulateSubscription(planId)`, `cancelSubscription()`, `daysRemaining()` and `plan()` helpers; persisted `tino.subscriptionPlan` alongside `tino.subscription`; reset clears both. Rebuilt `/membership` in `experience.html` with a plan grid, current-plan status card and cancel action; added a `Member Â· Nd` header pill or Subscribe link; added subscribe alternatives to locked detail pages. Added CSS for plan grid, status card and header pill. Angular AOT preview build and TypeScript check pasïm¢G§²ÚîÆ­yØİXØÙYYÎÈ[˜[YYÚ[˜][Ûˆ™]\›œÈ‚‚•\İÈ[œÜXİHÔS[Ù[Ú]İ]ÛÛ›™Xİ[™Ëˆ^H\™H›İÔSX˜XÚÙY[YÜ˜][Ûˆ\İËˆØÜš\ËÕ\İTÛ[ÚÙKœÌH^XÚ]HØ\›œÈÚ[ˆ™XY[™\ÜÈ™]\›œÈLË‚‚ˆÈÈ˜XÚÙ[™XØÛİ[Øš[[™ÈÚXÚÜÈ8 %H›İ™[X™\ˆŒˆ
İYÚ[™ÊB˜İ™]™\İÜ™H[›ËœÛˆ\“QÙ]]Y]Y˜[ÙXİ™]Z[[›ËœÛˆK[›Ë\™\İÜ™X
Ø\›š[™ÜËÙ\œ›ÜœÊK[™İ™]\İ[›ËœÛˆK[›Ë\™\İÜ™X\ÜÙYˆM‹ÌMˆ\İË[˜ÛY[™ÈÙ]™[ˆ™]Èš[[™ËÙÛXZ[ˆ\İÈ›ÜˆXİ]™H\š[ÙËØÚY[YØ[˜Ù[][Û‹™XXİ]˜][Û‹[Ø[˜Ù[][Û‹^\™Y\š[ÙËİXØÙYYY\˜Ú\Ù\È[™[˜[Y[ˆÛYÜËˆH]™[ÜY[THÛ[ÚÙHÚXÚÈ™]ÚYÜİØYÙÙ\‹İŒKÜİØYÙÙ\‹šœÛÛ˜[™ÛÛ™š\›YY[Mˆ›İ]\ÎˆØ][ÙİYH
ŠKX[
ŠK]]

K[œÈ
JKÚXÚÛİ]
ŠKİXœØÜš\[ÛœÈ
ÊK[][Y[È
JH[™İš\HÙXšÛÚÜÈ
JKˆ›Èİš\HTHØ[ÙXšÛÚÈÚYÛ˜]\™H™\šYšXØ][ÛˆÜˆÔSZYÜ˜][Û‹Ø\XØ][ÛˆØ\È^\˜Ú\ÙY™XØ]\ÙH›È\İÙ^\ÈÜˆÛÜšÚ[™ÈÔS[œİ[˜ÙHÙ\™H]˜Z[X›K‚‚ÛÛ™šYİ\˜][Û‹[Û›HÚXÚÜÈ\™›Ü›YYˆ\Ù][™ÜËšœÛÛ˜ÛÛZ[œÈ[\Hİš\HÙ^\È[™^XÚ]ØØ[ÓÔ”ÈÜšYÚ[ÈÙXÜ™]È\™H^XİYœ›ÛH[š\›Û›Y[˜\šXX›\Ëİ\Ù\ˆÙXÜ™]ËˆHÙ[™\˜]YQˆZYÜ˜][Ûˆ[˜ÛY\ÈY[]HX›\Ëš[[™ÈX›\È[™™YHÙYYY[œÎÈØÜËÙ]X˜\ÙKÕ[›ÔØÚ[XKœÜ[Ø\È™YÙ[™\˜]YY[\İ[K‚‚ˆÈÈ›ØÚÙYÈ[™[™Â\Z[™ÈZYÜ˜][Û‹ÔSX˜XÚÙYØ][ÙİYH[YÜ˜][Û‹XØÛİ[\ÛÛ][Ûˆ[™İš\HÚXÚÛİ]İÙXšÛÚÈ›İ[™]š\È™\]Z\™HHÛÜšÚ[™ÈÔSÛÛ›™Xİ[Ûˆ[™İš\H\İÙ^\ËˆÔS˜Z[Y[ˆ\È^Xİ][Ûˆ[š\›Û›Y[Ûˆ[˜Ü\[Ûˆİ\ÜÈİš\HÜ™Y[X[ÈÙ\™H›İİ\YY‚“™]ÛÜšÈQÙ]]Y]Ø\È[˜]˜Z[X›NÈÙ™›[™H™\İÜ™H\ÙYQÙ]]Y]Y˜[ÙHÛ›H›Üˆ][›ØØ][Û‹ˆ›Ü›X[ÛÛ›™XİY™\İÜ™KØ]Y]™[XZ[œÈ™\]Z\™Y™Y›Ü™H™[X\ÙK‚ˆÈÈœ›Û[™ÚXÚÜÈ8 %›İ™[X™\ˆŒ‚‘œ›ÛHœ›Û[™ØˆœH[ˆÚXÚØ
\TØÜš\
H[™œH[ˆZ[œ™]šY]Ø
[™İ[\ˆSÕÜX›H™]šY]ÊH\ÜÙYÚ]›È\œ›ÜœËˆœ›İÜÙ\ˆ™]šY]È]‹ËÌLËŒŒŒNŒÚXÚÙY›İ]\ËÙX\˜ÚØ]™\Ë™XY\ˆYÚ[™Ë]Y[È[™[š[X][ÛˆÛÛ›ÛÈ[ˆX\›Y\ˆZ[\İÛ™\Ë‚‚•^[Û›H™XY\ˆ™\šYšYYÛˆ›İ™[X™\ˆŒˆÜ™XYİKYXYY\\‹][‹[ØÙX[‹İ^ØYÈYÙ\Èx $ÌMËœ™YH™]šY]ÈÛ[\È]YÙHˆ›ÜˆØÚÙY]\ËXİ\™H8¡¥^Û›H›Ü›X]ÙÙÛHİÚ]Ú\ÈšY]ÈÚ]İ]ÜÚ[™ÈXÙK™^\ØX›\È]YÙHMËYZ[ˆ[›ØÚÈÜ[œÈ[YÙ\ËÜ™XYÚ[‹\ÙX\˜Ú[Ù‹YÛÛ]ÙK[ÜİYX[[Û™ØÚİÜÈYÙHHÙˆHİ\YYYÙHÚ]Û™\İYZ[‹Û›Û‹XYZ[ˆ›İNÈ›ÈÛÛœÛÛH\œ›ÜœË‚‚]Y[È™\šYšYYÛˆ›İ™[X™\ˆŒˆØ]Y[Ø[™Ø]Y[ËÎœÛYØØY[™YH›ÛÚÜË›ÛÚÈİÚ]Ú[™È™\Ù\™\ÈÜÚ][Ûˆ\ˆ]KÚ\\ˆ˜]šYØ][ÛˆÛÜšÜË^KÔ]\ÙHY˜[˜Ù\È˜\œ˜][Ûˆ\ÜØYÙ\Ë›ÚXÙHİ[KÜÜYYÙ[XİÜœÈÛÜšË˜[œØÜš\ÚİÜÈ˜\œ˜][Ûˆ^È›ÈÛÛœÛÛH\œ›ÜœËˆ]Y[È\Ù\Èœ›İÜÙ\ˆÜYXÚŞ[\Ú\ÎÈ›È™XÛÜ™YİY[È˜\œ˜][Ûˆ\È[˜ÛYY‚‚”İXœØÜš\[Ûˆ›İÈ™\šYšYYÛˆ›İ™[X™\ˆŒˆÛˆİYÚ[™ØˆÛY[X™\œÚ\™[™\œÈ™YH[œÈÚ]šXÙ\È[™™[™Yš]\İÎÈİ\[™ÈH[›X[[ˆÚİÜÈHİ\œ™[\[ˆİ]\ÈØ\™ÍKY^H^\KHY[X™\ˆ0­ÈÍYXY\ˆ[[™H™[™]È\È[˜]ÛÈ[›ËœİXœØÜš\[Û”[˜[™[›ËœİXœØÜš\[Û˜\™HÜš][ˆÈØØ[İÜ˜YÙNÈHXœ˜\HÚİÜÈ[™YHİ\YY]\ÈÚ[HXİ]™NÈØ[˜Ù[[™È™[[İ™\ÈHİ]\ÈØ\™[™XY\ˆ[ÛX\œÈ›İİXœØÜš\[ÛˆÙ^\Ë™]›ÚÙ\ÈİXœØÜš\[Û‹[Û›HXØÙ\ÜÈ[™ÙY\ÈH™]š[İ\ÛH\˜Ú\ÙYX[ØÙX[˜[›ØÚÙYÈØÚÙY]Z[YÙ\ÈÚİÈHİXœØÜšX™H[\›˜]]™NÈ›ÈÛÛœÛÛH\œ›ÜœËˆ\È\ÈHœ›İÜÙ\‹[ØØ[[[ÈÚ[][][Û‹›İH^[Y[Üˆ[][Y[\İ‚‚YZ[š\İ˜]Üˆ™]šY]ÈØ\È™\šYšYYÛˆÈ›İ™[X™\ˆŒˆ™Z™Xİ[™ÈÜ›Û™ÈÜ™Y[X[ËXØÙ\[™ÈH[[ÈÜ™Y[X[È[™™Y\™Xİ[™ÈÈHXœ˜\KÚİÚ[™È[™YHİ\YY]\È\È[›ØÚÙYÜ[š[™ÈH[ŒK\YÙH[\İ˜]Y™XY\ˆÚ]İ]H\˜Ú\ÙK\œÚ\İ[™ÈY\ˆ™[ØY[™ÛX\š[™ÈXØÙ\ÜÈÛˆ^]
Xœ˜\HÛİ[™]\›œÈÈ™\›ÊKˆ›ÈÛÛœÛÛH\œ›ÜœÈÙ\™HØœÙ\™Yˆ\ÈÛ›H™\šYšY\ÈHØØ[[[ÈØ]NÈ]\È›İ[ˆ]][XØ][ÛˆÜˆ[][Y[\İ‚‚•HXY\\ˆ[ˆ[ˆØÙX[ˆØ\È[ÛÈ™\šYšYYÛˆÈ›İ™[X™\ˆŒˆÛÛ\ÜÙYÛİ™\ˆ[™[MÈ\š]™YYÙH[XYÙ\ÈØYœ™YH™]šY]ÈİÜÈ]YÙH‹Y]ËXØ\[™Ú[][]YÚXÚÛİ][›ØÚÈH[™XY\‹YZ[ˆ™]šY]ÈÜ[œÈ]ÛË[™™^\ØX›\È]YÙHMÈÚ]›ÈÛÛœÛÛH\œ›ÜœË‚‚”™X[˜XÚÙ[™Y[]KÜ^[Y[Ù\šXÙ\È^\İÛˆİYÚ[™Ø]\™H›İ[™]ËY[™™\šYšYYÈ›İXİYYYXKœ›Û[™]ËXš[[™È[YÜ˜][Û‹›ÙXİ[ÛˆĞKÛÙ™›[™H™Z]š[İ\ˆ[™XØÙ\ÜÚXš[]H]Y]È™[XZ[ˆ[™[™Ë‚‚‘]\™H\İÎˆ˜Y^Û\Ú[ÛˆYØZ[œİ™X[ÔS[š\]YHÛYÈ[™›Ü˜Ù[Y[ZYÜ˜][ÛœÈÛˆœ™\Ú]X˜\ÙNÈ™YÚ\İ\‹ÛÙÚ[‹ÛÙÛİ]ÛYHÚ]™X[ÔSÈÚXÚÛİ]™Y\™XİÚ]İš\H\İÙ^\ÎÈÚYÛ™YÚY[\İ[ÙXšÛÚÜÈ\Ú[™Èİš\HÓHš^\™\ÎÈXØÛİ[\ÛÛ][Ûˆ[™[][Y[\ÛÛ][ÛÈÙ™›[™H™\İ\Ù]šXİ[Û‹ØXØÛİ[İÚ]Ú[™ÎÈØ\[ÛœÈ[™Ù^X›Ø\™È˜XÚİ\™\İÜ™K‚ƒB