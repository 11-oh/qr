# 11-OH QR

A free QR code generator: Angular front end + ASP.NET Core (.NET 10) API that generates QR codes with [QRCoder](https://github.com/codebude/QRCoder).

```
api/   ASP.NET Core minimal API  (http://localhost:5022)
web/   Angular app               (http://localhost:4200, proxies /api to the API)
```

## Run locally

Terminal 1 (API):

    cd api
    dotnet run --no-launch-profile --urls http://localhost:5022

Terminal 2 (web):

    cd web
    npm install
    npx ng serve

Open http://localhost:4200.

## API

`GET /api/qr`

| Param | Default | Notes |
|-------|---------|-------|
| `text` | required | up to 1500 characters |
| `format` | `png` | `png` or `svg` |
| `size` | `10` | pixels per module, 2-40 |
| `width` | none | target width in pixels, 64-4096; wins over `size`. The real width is returned in the `X-Qr-Width` header |
| `dark` / `light` | `000000` / `FFFFFF` | 6-digit hex, no `#` |
| `ecc` | `M` | error correction: `L`, `M`, `Q`, `H` |
| `download` | `false` | `true` sends a download header |

### Logo in the middle

`POST /api/qr` takes the same fields as a `multipart/form-data` form, plus:

| Field | Default | Notes |
|-------|---------|-------|
| `logo` | none | PNG, JPG or SVG file, up to 1 MB. Checked by content, not file name. |
| `logoSize` | `18` | percent of the code width, 10-22 |
| `logoBackground` | `true` | plain backing in the light colour behind the logo |

- With a logo, error correction is raised to at least `Q` (and `H` above 15%) so the code still scans. The effective level is returned in the `X-Qr-Ecc` header.
- SVG logos need `format=svg` (a PNG code cannot embed a vector logo here). PNG and JPG logos work with both formats.
- Logos are processed in memory and never stored. Rasters are decoded and re-encoded as PNG; an SVG logo is embedded as an inert image, never as inline markup, and SVGs with a DOCTYPE or external references are refused.
- PNG logos are drawn with SkiaSharp (works on Windows and Linux); SVG output uses QRCoder's built-in logo support.

`GET /api/health` returns `{"status":"ok"}`.

Invalid input returns HTTP 400 with `{ "error": "..." }`.

## Before going public

- Pick hosting (e.g. Azure Static Web Apps for `web/` + App Service or Container Apps for `api/`).
- Set `AllowedOrigins` in the API config if the front end is on a different origin.
- Consider rate limiting on `/api/qr`.

## Tests

Every pull request runs the same checks in GitHub Actions (build, API tests, web tests). To run them locally:

```powershell
dotnet test tests/QrCode.Tests/QrCode.Tests.csproj      # API tests
cd web
npm ci
npx ng test --no-watch              # web tests
```

The API tests cover input validation, PNG and SVG output, colors and the download header. The web tests cover the live preview and the light/dark toggle.

## License

Source-available under the [PolyForm Noncommercial License 1.0.0](LICENSE). You can read, run, fork and learn from this code, and use it for personal, educational, charitable or other noncommercial purposes. **Commercial use is not allowed without a separate license** from 11-OH; open an issue on this repository to ask about one. This is not an OSI-approved open-source license.

## Name and logo

The license above covers the code only. The 11-OH name and logo are not licensed with it: you may not use them to name or promote your own product or service. Saying where the code came from ("based on 11-OH QR") is fine.
