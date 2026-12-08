# Automatic synchronization implementation status

Updated: 2026-12-08 (Asia/Hebron)

## Release 2.1.0

- Recovery-safe protocol v2 synchronization is implemented for desktop and mobile.
- Existing and recovered IndexedDB rows remain pending until the desktop commits and acknowledges them under protocol v2.
- A full mobile IndexedDB snapshot is committed to `raheeq-recovery-backups` before the first network synchronization.
- Pull adds records that are absent locally; it never treats remote absence as deletion and never silently overwrites an existing mobile record.
- Recovery tools remain available under Mobile Settings and have been removed from the Orders page.
- Pairing uses single-use expiring tokens, hashed persistent device credentials, replay rejection, revocation, restricted CORS, and HTTPS.
- Desktop production data and the previous release were backed up before publishing.

## Verification

- 34 automated tests pass, including mobile upgrade/recovery safety, legacy first sync, empty/existing desktop cases, settings history, ten retries without duplication, conflicts, authentication, replay rejection, and revocation.
- Published desktop starts from `release/Raheeq-Desktop-Review/Raheeq.exe`.
- Live HTTPS health passed on `https://10.99.99.170:5187/api/sync/health` using the generated certificate chain.
- Live pairing, unauthorized rejection (401), authenticated pull (200), replay rejection (401), empty push (200), and acknowledgement (200) passed without writing business records.
- The Windows firewall rule still requires an Administrator PowerShell session; the exact command is included in the release report.
