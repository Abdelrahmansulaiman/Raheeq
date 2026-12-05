# Raheeq Full System Audit

This matrix records verified state; code presence alone is not treated as PASS.

| Requirement | Desktop | Mobile | Settings | Persistence | Sync | Automated/UI verification | Remaining issue |
|---|---|---|---|---|---|---|---|
| Shared delivery and profit calculations | FIXED AND VERIFIED | FIXED AND VERIFIED | Partial | PASS | Partial | 23 automated tests pass | Mobile settings are still local defaults |
| Final customer amount input | FIXED AND VERIFIED | FIXED AND VERIFIED | N/A | PASS for new orders | Partial | Build verified; physical UI pending | Existing-order full editor is incomplete |
| Pending/delivered/returned workflow | FIXED AND VERIFIED | FIXED AND VERIFIED | N/A | PASS in stores | Partial | Status transitions covered partially | Returned inventory confirmation is missing |
| Desktop startup with existing data | FIXED AND VERIFIED | N/A | N/A | PASS after SQLite compatibility fix | N/A | Executable smoke launch succeeds | Close running instance before rebuilding |
| Product price propagation | FIXED AND VERIFIED | FIXED locally | Partial | PASS desktop/mobile local persistence | Export fallback only | Build verified; browser/physical device pending | Bidirectional desktop/mobile sync still requires import acknowledgement UI |
| Dashboard KPIs | Partial | Partial | Partial | PASS from stored orders | Partial | Build verified | Daily/monthly filters and charts remain |
| Daily/monthly reports | Partial | NOT IMPLEMENTED | Partial | Calculator tested | Partial | Daily calculator covered by tests | UI report pages remain |
| Excel import/export | NOT IMPLEMENTED | NOT IMPLEMENTED | NOT IMPLEMENTED | N/A | N/A | Not verified | Requires XLSX implementation |
| Meta read-only integration | Requires manual verification | Summary only | Requires manual configuration | Partial | Partial | Mock/live credentials unavailable | Owner Meta credentials required |
| Inventory reservations/returns | Partial | NOT IMPLEMENTED | N/A | Partial | Partial | Purchase tests pass | Full reservation lifecycle remains |
| Physical iPhone offline/sync | Requires manual verification | Requires manual verification | Partial | IndexedDB persistence exists | Partial | Not physically tested | iPhone and trusted HTTPS required |

## Verified commands

- `dotnet build Raheeq.slnx --no-restore` — passed with 0 errors.
- `dotnet test tests/Raheeq.Tests/Raheeq.Tests.csproj --no-restore` — 23/23 passed.
- Desktop executable smoke launch — passed after adding compatibility handling for legacy SQLite databases.

## Settings root cause and correction

The desktop settings save path persisted products, but mobile order entry used hardcoded prices and delivery values. Mobile also had no persisted settings store. A versioned IndexedDB `settings` store and `/settings` page were added; mobile order creation now reads the persisted settings for product prices, acquisition cost, delivery regions and advertising budget. Desktop reloads products after saving so its new-order defaults refresh immediately.

The acquisition-cost defect had a second root cause: `BusinessSettings.DefaultAcquisitionCost` and each `Product.AcquisitionCostPerKg` were independent. Saving the general setting did not update products still inheriting the old default, so new desktop order lines continued snapshotting 20. Desktop `SaveSettings` now propagates the changed default only to products whose cost equals the previous default; explicit product-specific costs are preserved. New order lines continue to snapshot `Product.AcquisitionCostPerKg`, while historical `OrderLine.HistoricalAcquisitionCostPerKg` remains unchanged.

## Important known limitation

Desktop product settings now reload into the desktop order form. Mobile settings are persisted locally and used offline. Full bidirectional synchronization of settings between desktop and mobile still requires completing the import acknowledgement/conflict UI; no physical iPhone synchronization was claimed.
