# Logo upload and size presets: short design

Status: approved by the owner in chat on 2026-12-09.

## Intent
People use these codes to send someone a link to scan or open on a phone. They want their own logo in the middle of the code and a clear choice of output size.

## Goals
- Upload a PNG, JPG or SVG logo and place it in the middle of the code, for PNG and SVG output.
- Choose the output width from presets (Small 256, Medium 512, Large 1024, Print 2048 px) or a custom value, and see the real resulting width.
- Codes with a logo still scan.

## Non-goals
- Storing logos or codes. Nothing is saved; the logo is processed in memory.
- Accounts, history, templates (eCards come later).
- Rasterising an SVG logo into a PNG code (needs another library); PNG output takes a PNG or JPG logo.

## Approaches considered
1. QRCoder `QRCode` + System.Drawing for PNG logos: simplest, but Windows-only, which would tie Azure hosting to Windows.
2. **Chosen:** keep QRCoder's PNG writer and composite the logo with SkiaSharp (cross-platform); use QRCoder's built-in `SvgLogo` for SVG output.
3. Draw everything client-side: moves the work to the browser and loses the API for other callers.

## Design
- `GET /api/qr` stays as is for codes without a logo and gains `width` (64 to 4096 px; overrides `size`).
- New `POST /api/qr` (multipart form): the same fields plus `logo` (file), `logoSize` (10 to 22, default 18, percent of the code width) and `logoBackground` (default true, a backing in the light colour so the logo stays legible).
- Logo rules: at most 1 MB; recognised by content, not file name (PNG, JPEG, or SVG that parses as XML with DTDs prohibited); decoded image at most 16 megapixels. Rasters are decoded and re-encoded as PNG at up to 512 px. An SVG logo is embedded as an image tag with a data URI, never as inline markup.
- Scan safety: with a logo, error correction is raised to at least Q, and to H when the logo is larger than 15%. The effective level and width are returned in `X-Qr-Ecc` and `X-Qr-Width` headers.
- Web: logo file picker, size slider, backing switch, size presets with custom width, shows the actual width and the raised error correction. The preview and download use fetched blobs because a POST can't feed an image tag.
- Tests: API tests for each rule and failure case, plus web specs.

## Left to the builder
Exact wording of messages and layout, within the existing styling and dark mode.
