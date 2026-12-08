# Raheeq engineering rules

- Every business logic modification, settings change, bug fix, and user-facing feature must be implemented consistently across desktop and mobile.
- All business settings must be consumed from persisted configuration through shared services.
- Hardcoded operational prices, delivery fees, acquisition costs, and advertising budgets are prohibited.
- Every settings-related change requires regression tests covering persistence, propagation, historical data protection, and synchronization.
- Every completed mobile or shared change must be tested, committed, pushed to the existing GitHub repository, deployed through the existing GitHub Pages workflow, and verified at the existing PWA URL without clearing IndexedDB or reinstalling the PWA.
- Every completed desktop change must be tested and published to `release/Raheeq-Desktop-Review`, keeping the executable at `release/Raheeq-Desktop-Review/Raheeq.exe` and preserving production data, settings, certificates, pairing state, and backups.
- Shared business logic, settings, financial, synchronization, or shared UI changes require compatible desktop and mobile releases in the same update.
- Before desktop publishing, create a recoverable rollback copy of the previous release and never replace or delete the production SQLite database.
- Deployment reports must state build and test results, desktop version and executable path, mobile version and URL, commit hash, push status, and GitHub Pages deployment status; never report unverified deployment as successful.
