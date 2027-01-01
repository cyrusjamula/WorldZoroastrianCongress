# Public archive

The static pages and Blazor search both consume the verified public snapshot. Run the [engineering gates](../docs/engineering.md) first to confirm snapshot equality. The client uses the same CongressIndex.Search as future read-only consumers. The catalogue remains navigable before WebAssembly starts. The build generates directory indexes and canonical URLs for every visible record, including speakers when present.

## Local verification

From the repository root, use the pinned SDK, Node 22 or newer and a local Chrome binary. Set CHROME_PATH to that executable or install the Playwright Chromium build. Use a fresh output directory for each release so removed records cannot survive a rebuild.

```sh
dotnet restore web/Wzc.Web.csproj --locked-mode
dotnet publish web/Wzc.Web.csproj -c Release --no-restore -o artifacts/catalogue
npm ci --prefix web --ignore-scripts
node web/render.mjs artifacts/catalogue/wwwroot http://127.0.0.1:4173
node web/check.mjs artifacts/catalogue/wwwroot
```

The check starts a temporary loopback server. For manual inspection, serve the generated wwwroot on a secure origin or localhost with directory indexes and application/wasm. Regenerate with the approved HTTPS origin before release. This build assumes a dedicated origin at the root. No production hostname or deployment is configured.

## Offline policy

The worker precaches a build-specific allowlist of HTML routes, compiled client assets and icons. External sources, arbitrary requests, API responses and account pages are outside the cache. Search terms remain in memory. Apply an available update under Offline access or close all tabs and reopen. Clearing unregisters the worker, removes archive caches and remembers the opt-out. External source checks require connectivity.

## Acceptance

MSTest and bUnit instrument the web project alongside the shared library and coverage gate. The coverage inventory includes Program.cs and Catalogue.razor. Chromium exercises the published UI and worker. Browser assertions do not measure JavaScript line or branch coverage.

Before accepting #25, record physical device and OS versions, browser, install action, standalone launch, touch navigation, screen reader, offline search after restart, update and clear behavior on iOS and Android. Confirm direct deep links and MIME types on the eventual hosting candidate in M06.
