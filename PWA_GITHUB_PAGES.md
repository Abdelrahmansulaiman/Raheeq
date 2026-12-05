# Raheeq Mobile PWA — GitHub Pages

## Deployment

The workflow is `.github/workflows/mobile-github-pages.yml`. Push the repository to GitHub with the `main` branch, then enable **Settings → Pages → Source: GitHub Actions**. The workflow publishes `src/Raheeq.Mobile` in Release mode, injects the repository base path, copies `index.html` to `404.html` for SPA routes, and deploys with Pages.

## HTTPS installation URL

`https://<github-owner>.github.io/<repository-name>/`

The exact URL cannot be determined in this checkout because no Git remote/repository owner is configured. After the first successful workflow run, GitHub displays the exact URL in the Pages environment and workflow summary.

## Offline and data safety

- Manifest name and short name are `رحيق` with `display: standalone`.
- 192px and 512px icons are included.
- Blazor's published asset manifest is cached by the service worker; navigation falls back to cached `index.html`.
- IndexedDB stores orders, expenses, purchases, and settings. Database upgrades add stores without deleting existing stores or records.
- No database files, customer records, backups, certificates, or Meta credentials are packaged by the workflow.
- The service worker uses cache versioning and removes only old HTTP caches; it does not touch IndexedDB.

## Manual fallback

If repository permissions prevent Actions deployment: build with `dotnet publish src/Raheeq.Mobile/Raheeq.Mobile.csproj -c Release -o release/Raheeq-Mobile-PWA`, upload the contents of `release/Raheeq-Mobile-PWA/wwwroot` to a Pages branch or `/docs`, replace the root `<base href="/" />` with `/<repository-name>/`, copy `index.html` to `404.html`, and enable Pages for that branch/folder.
