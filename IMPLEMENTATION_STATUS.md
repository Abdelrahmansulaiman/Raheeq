# Implementation Status

Last updated: 2026-12-05

## Implemented

- .NET 10 clean solution with Core, Infrastructure, Shared UI, WPF Blazor Hybrid, Blazor WebAssembly PWA, and xUnit projects.
- Arabic RTL Windows dashboard with working order entry/list/status/payment workflow, stored financial summaries, product price editing, weighted-average purchases, inventory display, expenses, advertising coverage, break-even/target calculator, editable business settings, and manual backups.
- SQLite persistence under `%LOCALAPPDATA%/Raheeq/Data` with seeded editable product defaults and transactional writes.
- Arabic mobile-first multi-product order entry plus working Orders, Expenses, Purchases, and Sync pages; includes negotiated totals, discounts, gifts, customer phone/region, delivery subsidy, order status, live decimal calculations, order delivery/payment updates, PWA manifest, service worker, safe-area UI, IndexedDB persistence, pending-sync counter, and pending-record export.
- Financial engine for historical costs, gifts, delivery subsidies, confirmed/delivered/collected separation, actual/expected profit, advertising coverage, break-even, and target planning.
- Inventory movement model with reservations, delivery handling without double deduction, gifts, returns, purchases, and adjustments.
- AES-256-GCM encrypted synchronization file format with PBKDF2 key derivation.
- Transactional idempotent sync import and explicit financial conflict detection using GUID and version.
- Manual and automatic SQLite backup primitives.
- Read-only Meta Marketing API v26.0 client with daily ad-level Insights, pagination, error handling, unavailable metric handling, and messaging-action aggregation.
- Advertising profitability calculations with safe zero-denominator behavior.
- Documentation for finance, iPhone installation, Meta setup, and local Wi-Fi/certificate requirements.
- Sensitive databases, tokens, certificates, backups, and exports excluded from Git.

## Verification

- SDK: .NET 10.0.400.
- `dotnet build Raheeq.slnx --no-restore`: succeeded, 0 warnings, 0 errors.
- `dotnet test`: 16 passed, 0 failed, 0 skipped, including IndexedDB-compatible JSON round-trip and real SQLite persistence with historical line amounts.
- Desktop runtime smoke test: window process remained running after startup. Fixed the prior WebView2 crash by targeting `net10.0-windows10.0.19041.0` and restoring the required Windows SDK reference.
- SQLite native bundle explicitly upgraded to 3.0.5 after reviewing the current NuGet release, avoiding the vulnerable 2.1.11 native dependency.

## Manual setup and limitations

- A physical iPhone is required to validate Safari Add to Home Screen, storage eviction behavior, local-network permission, trusted local CA, CORS, and direct Wi-Fi HTTPS synchronization.
- Meta requires the owner's app, ad account ID, and `ads_read` access token. No credential is included and no live API call was fabricated.
- The HTTPS sync listener/QR lifecycle is documented but not exposed as a finished UI control; encrypted file primitives and transactional imports are implemented.
- Excel/CSV import preview/export and a full backup/restore UI remain pending.
- Meta token storage UI and Windows Credential Manager integration remain pending.
- Advanced charts and every detailed order editing/filtering screen remain pending; dashboard values already come from stored records rather than mock data.
