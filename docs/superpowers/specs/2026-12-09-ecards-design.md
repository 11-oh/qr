# eCards: design

Status: draft for the owner's approval (2026-12-09). Builds on the QR app (logo upload and size presets are already merged).

## Intent and why
People send others a link to open on a phone. The owner wants the QR app to also make **eCards**: a person fills in a template, sees the finished card, and gets a link plus a downloadable QR code (SVG or PNG) for it. Whoever scans or opens the link sees the card on a page. It is a second product for the 11-OH brand and a reason for people to come back to the site.

Two kinds of card:
- **Business card:** name, title, phone, email, website, photo, logo.
- **Greeting cards:** Birthday, Anniversary, Get well soon, Congratulations. Each has its own colours and illustrations.

## Decisions made by the owner
- Built inside the existing QR app and API (not a separate app).
- A card's link stays live **forever unless its creator deletes it**.
- Business card fields exactly as listed above; a "Save contact" button and tap-to-call / tap-to-email links are wanted.
- Each greeting card has its own look with colours and illustrations.
- No sign-up (the app's existing promise).

## Goals
- Make a card in a minute: pick a template, fill the form, see the exact card, publish.
- Cards work on a phone, in light and dark mode.
- A creator can delete their card without an account.
- Personal details are not exposed beyond the people who have the link.

## Non-goals
- Accounts, editing a published card, expiry, analytics, directories or search of cards, sending email or text from the site, payments, a moderation dashboard (reports are collected; reviewing them comes with the admin work later), custom colours or user-made templates, SVG photo or logo uploads for cards.

## Anti-goals (would make this a failure even if it technically works)
- Cards that can be listed, scraped or guessed.
- User-supplied content that can run script on our site, or links that carry people somewhere dangerous.
- Personal data leaking through logs, referrers or search engines.
- Losing a creator's ability to delete (the manage link) through a design slip.

## Constraints
- Angular 22 (standalone, signals, zoneless) front end and ASP.NET Core .NET 10 minimal API, as today. PolyForm Noncommercial licensing and the name-and-logo notice are unchanged.
- Hosting is not decided: Azure SQL is the planned database. Keep storage behind an interface so only the provider changes.
- Free, anonymous, public: assume abuse.

## Approaches considered
1. **Inside the existing QR app and API (chosen by the owner).** One site, one deploy, reuses the QR generator and logo pipeline. Trade-off: the free QR tool and card hosting share one abuse surface and one place personal data lives, so limits and care matter more.
2. A separate "11-OH Cards" app. Cleaner isolation of personal data but a third repo, build and host.
3. No storage, card inside the link. Cannot hold photos or logos, makes dense QR codes and cannot be deleted. Rejected.

## Design

### Data
One `Card` record:
- `Id`: 12 random base-62 characters from a cryptographic generator (about 71 bits); never sequential.
- `Kind`: `business`, `birthday`, `anniversary`, `getwell`, `congrats`.
- Text fields: `Name`, `Title`, `Phone`, `Email`, `Website` (business); `ToName`, `Message`, `FromName` (greeting). Unused fields stay empty.
- `Photo` and `Logo`: bytes plus content type (business only).
- `ManageTokenHash`: SHA-256 of a 32-byte random token. The token itself is never stored.
- `CreatedUtc`.
- A `Report` record (card id, reason up to 300 chars, time) for the report link.

Storage: Entity Framework Core. SQLite file for development and tests (path from configuration, git-ignored); the SQL Server provider for Azure SQL later. `EnsureCreated` is fine for now; move to migrations before production.

### API (all under `/api/cards`)
- `POST /api/cards` (multipart): create. Returns `{ id, url, manageToken }`; the front end builds the manage link. 201 on success.
- `GET /api/cards/{id}`: public JSON of the card (no token hash). 404 for missing or deleted alike.
- `GET /api/cards/{id}/photo` and `/logo`: the stored image with `Cache-Control`, `X-Content-Type-Options: nosniff`.
- `GET /api/cards/{id}/contact.vcf`: vCard 3.0 (name, title, tel, email, url). All values escaped; newlines and control characters stripped so a field cannot inject extra vCard lines. No photo in the vCard.
- `DELETE /api/cards/{id}` with header `X-Manage-Token`: constant-time comparison of the hash; deletes the card and its images permanently. Wrong token and missing card both return 404.
- `POST /api/cards/{id}/report`: stores a report.
- Every `/api/cards` response sends `X-Robots-Tag: noindex, nofollow` and `Referrer-Policy: no-referrer`.
- Rate limits per client IP (ASP.NET Core rate limiter): create 10 per hour, delete attempts 20 per hour, report 10 per hour. Behind a proxy the forwarded client IP must be configured at hosting time.

### Validation
- Lengths: name 80, title 80, email 120, website 200, phone 30, to/from 60, message 500. Control characters removed, whitespace trimmed.
- Phone: digits, spaces and `+ - ( ) . ext` only. Email: a basic format check, no deliverability check. Website: must be `http` or `https` (a missing scheme gets `https://` added); anything else, including `javascript:` and `data:`, is refused.
- Business card: name required. Greeting card: message required, the rest optional. Unknown `kind` refused.
- Photo (max 1 MB upload) and logo: PNG or JPEG only, checked by content, decoded with limits (16 megapixels) and re-encoded: photo to at most 600 px on the long side, logo to at most 400 px, which also strips hidden data. Reuse the QR logo pipeline code rather than copying it. SVG is refused for cards because we would be serving a stranger's SVG from our own address.

### Front end
- Add the Angular router. The current QR tool becomes a page component (existing behaviour and tests unchanged); the root becomes a shell with a small header nav (QR codes, eCards), the theme toggle and `<router-outlet>`.
- Routes: `/` QR tool; `/cards` template chooser (five tiles with a small illustration each); `/cards/new/:kind` the form with a live preview that is the same card component the public page uses; `/c/:id` the public card page; `/manage/:id` the manage page.
- Publishing: a notice and required checkbox before the button ("Anyone with the link can see this card, including the details you entered"). After publishing, a result page shows: the card link with a Copy button; the QR code for it (reusing `/api/qr`, with the size presets, and an option to put the card's logo in the QR centre for business cards); download SVG or PNG; and the **manage link** in a strongly worded box ("This is the only way to delete your card. Save it now. We can't recover it").
- The manage link is `/manage/{id}#{token}`. The token lives in the URL fragment so it is never sent to the server, written to logs or passed in a Referer header; the manage page reads it and sends it in the `X-Manage-Token` header on delete, behind a confirm step.
- Public card page: shows the card in its own palette in both light and dark mode, `Save contact` (business), tap-to-call and tap-to-email links, the website as a link with `rel="noopener noreferrer nofollow ugc"` opening in a new tab, a small "Report this card" link, and a "Make your own" link to `/cards`. It sets `<meta name="robots" content="noindex">`. Deleted or missing cards show a plain "This card isn't available" page.
- All user text is shown through Angular bindings only (never `innerHTML`). Photos and logos come from the image endpoints.
- Templates: one Angular component per kind, each with a palette (CSS variables) and original SVG illustrations drawn for this project (balloons and confetti for Birthday, rings for Anniversary, flowers for Get well soon, streamers and stars for Congratulations; a clean neutral design for the business card). The artwork is the owner's to protect, so no third-party stock art or fonts that need a licence.

### Errors and messages
Plain messages from the API (`{ error }`) shown next to the form. A failed delete does not reveal whether a card exists.

### Testing
- API: create, fetch, delete and wrong-token flows; each validation rule and limit; image checks including a fake PNG, an oversize file and an SVG; the vCard escaping (a name containing a newline cannot add a line); the noindex and referrer headers; rate limits trigger; 404 for a deleted card; IDs are 12 characters and unique; the token hash, not the token, is stored.
- Web: template chooser, form validation, live preview, publish gating on the checkbox, manage-link display, delete flow with confirm, public page rendering for each kind, deleted-card page, no raw HTML rendered from a message containing `<script>`.
- Scan test as before: the card's QR decodes to the card URL.

## Left to the builder
Exact visual design inside the palettes above, form layout, copy text for notices, the Report dialog's wording, and file layout.

## Open items (owner)
- Whether to show a small "Made with 11-OH" line on public cards (not included unless asked).
- Reviewing reports needs the admin sign-in work planned for Azure.
- Hosting must serve `index.html` for `/c/*` and `/manage/*` deep links and set the real client IP for rate limiting.
