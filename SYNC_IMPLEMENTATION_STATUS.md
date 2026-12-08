# Automatic synchronization implementation status

Updated: 2026-12-08 (Asia/Hebron)

## Implemented locally

- Protocol v2 HTTPS sync server embedded in `Raheeq.exe` and bound on port 5187.
- Automatic LAN IPv4 detection and local CA/server certificate provisioning outside the repository.
- Public root certificate download endpoint.
- Five-minute, single-use pairing tokens, QR generation, persistent hashed device credentials, revocation, bearer authentication, replay rejection, request limits, and restricted PWA CORS.
- Transactional version-aware push/pull for orders, order lines, customer/order fields, expenses, purchases, products, and business settings.
- Idempotent legacy mobile record upload, deletion flags, duplicate prevention, and explicit conflict reporting.
- IndexedDB schema upgrade preserving existing stores and records; automatic sync on open, foreground, network return, local changes, and a one-minute active interval.
- Arabic mobile and desktop synchronization UI, manual sync, status, counts, errors, pairing, QR, certificate/address information, and emergency-only export/import.
- Historical order costs remain immutable when acquisition settings change.
- Permanent deployment requirements added to `AGENTS.md`.

## Verification completed

- Release solution build: passed.
- JavaScript syntax check: passed.
- Automated tests: 27 passed, 0 failed, including legacy import/idempotency, same-version conflict detection, and settings propagation with historical cost protection.
- Desktop self-contained publish produced `release/Raheeq-Desktop-Review/Raheeq.exe` (version 2.0.0).
- Rollback copy: `release/rollback/Raheeq-Desktop-Review-20261208-104908`.
- Commit: `51b52f7f33eae1bf9a30ffec560c11d5247fbde0`.

## External blockers / next executable steps

1. `git push origin main` was rejected by the execution approval reviewer because publishing to the remote default branch requires explicit approval of that exact destination and payload. After approval, run `git push origin main`, wait for `.github/workflows/mobile-github-pages.yml`, and verify `https://abdelrahmansulaiman.github.io/Raheeq/` serves version 2.0.0.
2. Adding the private-only firewall rule requires an elevated Administrator process. Run the already attempted `netsh advfirewall firewall add rule` command as Administrator for `Raheeq.exe`, TCP 5187, Private profile only.
3. Launch the published desktop executable interactively once so certificate provisioning completes, then record the generated root path/fingerprint and validate the LAN HTTPS endpoint. Automated hidden launch did not leave a persistent UI process in the managed execution environment, so no certificate fingerprint or successful LAN endpoint result is claimed.
4. Perform the final physical iPhone acceptance checks: install/trust the public CA, confirm Safari Local Network permission, pair, and execute Tests A-L against isolated records before using synchronization with production records.
