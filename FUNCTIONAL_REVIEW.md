# Raheeq V1 Functional Review

Legend: **Implemented and verified**, **Partially implemented**, **Missing**, **Requires manual configuration**.

| Area | Status | Findings / next action |
|---|---|---|
| Order model and historical prices | Implemented and verified | Decimal quantities, multiple lines, gifts, discounts, delivery, notes and historical cost are stored. Added order number, address, advertising source and lifecycle timestamps. |
| Order editing/search/duplicate | Partially implemented | Status/payment editing exists; full line editing, search, filtering and duplicate actions remain. |
| Status and payment workflow | Partially implemented | Independent status/payment controls exist; mobile now supports جديد، قيد التجهيز، قيد التوصيل، مستلم، راجع، لم يتم التسليم. Quick actions and returned-inventory workflow remain. |
| Financial calculations | Implemented and verified | Decimal arithmetic, historical cost, gifts and net delivery are covered by automated tests. Returned/cancelled inventory reversal still needs end-to-end UI workflow. |
| Products and prices | Implemented and verified | Editable retail/wholesale prices and costs; fractional kg supported. Packaging setting exists and defaults to zero. |
| Delivery rules | Partially implemented | Region defaults, net delivery calculation and delivery responsibility enum exist; explicit UI selector and shared-cost workflow remain. |
| Daily register and dashboard | Partially implemented | Added tested `DailyRegisterCalculator` for calendar-day rows and projected/realized separation; desktop screen, date filters and charts remain. |
| Advertising / Meta | Requires manual configuration | Read-only Meta client skeleton and manual advertising expense entry exist; credentials and live verification are required. |
| Budget coverage / break-even | Implemented and verified | Plan calculator and monthly calendar-day coverage exist; mixed-product calculator and projected-vs-realized split need expansion. |
| Inventory and purchases | Partially implemented | Purchases and weighted cost exist; reservation, release, returned-resellable confirmation and manual adjustments need completion. |
| Mobile offline / sync | Partially implemented | IndexedDB persistence/export and pending indicators work; physical iPhone sync/import verification and conflict UI require manual testing. |
| Desktop startup | Implemented and verified | Release/debug build succeeds and executable starts with WebView2 installed. |

## Verification performed

- `dotnet build Raheeq.slnx --no-restore`: passed with 0 warnings and 0 errors.
- `dotnet test tests/Raheeq.Tests/Raheeq.Tests.csproj --no-restore`: 18/18 passed, including Phase 2 acceptance data and unpaid/cancelled behavior.
- Desktop executable smoke launch: process remained running for 4 seconds, then was stopped.

## Remaining manual setup

- Install/verify WebView2 Runtime on the desktop machine.
- Configure Meta `ads_read` credentials and verify against the real ad account.
- Test PWA offline mode and encrypted export/import on a physical iPhone.
- For Wi-Fi sync, use HTTPS with a trusted certificate; do not assume local HTTP works on iOS.
