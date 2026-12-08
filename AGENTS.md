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

# Mandatory Release and Deployment Policy

Every development task, bug fix, UI change, or business logic modification must end with an actual tested deployment.

## Desktop

After completing any desktop or shared-code modification:

- Build in Release mode.
- Run all relevant tests.
- Safely close the running application if necessary.
- Back up production data before migrations or publishing.
- Publish directly to `C:\Users\Bisan Co\source\repos\Raheeq\release\Raheeq-Desktop-Review`.
- Keep the executable name `Raheeq.exe`.
- Preserve the existing desktop shortcut.
- Launch the published executable and verify that it works.
- Never publish to an alternative release directory.

## Mobile

After completing any mobile or shared-code modification:

- Build the PWA in Release mode.
- Run relevant tests.
- Commit the changes.
- Push to the existing authorized GitHub repository and `main` branch.
- Trigger GitHub Pages deployment.
- Wait for successful deployment.
- Verify that the live application serves the latest version.
- Ensure existing iPhone installations receive the update.
- Never stop after a local build or Git commit.

## Shared Functionality

Any modification affecting shared functionality must be implemented, tested, and deployed on both desktop and mobile.

## Data Protection

Every deployment must preserve:

- Production SQLite records.
- Mobile IndexedDB records.
- Existing and unsynchronized orders.
- Settings and product prices.
- Certificates and device pairing information.
- Backups and recovery data.

Never reset or recreate production databases. Never require uninstalling the PWA or clearing browser storage. Never commit credentials, private certificates, or production data.

## Definition of Done

A task is not complete until all applicable requirements are satisfied:

1. Implementation completed.
2. Regression tests passed.
3. Release build succeeded.
4. Desktop published to the mandatory directory.
5. Mobile changes pushed and deployed through GitHub Pages.
6. Actual deployed versions verified.
7. Production data preserved.

The owner must never need to request publishing separately. Respect genuine external approval requirements and report specific blockers instead of claiming successful deployment. Include build, test, desktop release, GitHub push, and GitHub Pages deployment results in every completion report. These instructions apply permanently to all future tasks in this repository.

# Testing Efficiency and Usage Optimization

- Minimize unnecessary token consumption and Computer Use usage.
- Do not use Computer Use, mouse automation, screen recording, or repeated screenshots for routine development tasks.
- Do not manually navigate every application screen after each change.
- Prefer source inspection, CLI commands, automated tests, integration tests, database queries, and application logs.
- Run targeted regression tests for the modified functionality.
- Reuse existing tests instead of creating redundant tests.
- Verify desktop startup using process status, logs, and health endpoints where applicable.
- Verify mobile deployment using HTTP requests, deployment status, and application version checks.
- Use browser automation only when necessary to verify a specific UI issue that cannot be validated programmatically.
- Use Computer Use only when explicitly requested by the owner or when essential to diagnose an otherwise unverifiable issue.
- Avoid repeatedly auditing unchanged modules.
- Keep progress updates and final reports concise.
- Do not generate unnecessary documentation or repeat previously completed analysis.

Do not compromise financial accuracy, synchronization reliability, security, or production data protection to reduce usage. All mandatory build, test, release, and deployment requirements remain applicable.

# Post-Release User Acceptance Testing

- Implement requested changes.
- Run targeted automated regression and integration tests.
- Build and publish the desktop Release to the mandatory release path.
- Push and deploy the mobile PWA to GitHub Pages.
- Verify deployment programmatically.
- Stop after successful deployment and provide a concise summary.
- Do not perform extensive manual UI testing, Computer Use, mouse automation, or repeated screenshots.
- The owner performs visual and functional acceptance testing directly on the published desktop and iPhone applications.
- If the owner reports an issue, fix that specific issue, run relevant automated tests, and redeploy immediately.
- Do not repeat a full system audit after every modification.
- Financial accuracy, security, data preservation, and synchronization integrity must still be verified through automated testing before deployment.

# Mandatory Development Workflow

For every implementation or bug fix:

1. Implement the requested changes.
2. Run relevant automated tests.
3. Publish the desktop Release directly to `C:\Users\Bisan Co\source\repos\Raheeq\release\Raheeq-Desktop-Review`.
4. Commit and push changes to `origin/main`.
5. Deploy the mobile PWA to GitHub Pages automatically.
6. Wait for successful deployment and verify the published version programmatically.
7. Provide a short completion report.

The agent is responsible for the entire release and deployment process and must never leave publishing or GitHub Pages deployment to the owner. Do not use Computer Use, mouse automation, screenshots, or extensive manual UI testing unless explicitly requested. The owner performs manual acceptance testing after deployment on the actual desktop and iPhone applications. Preserve all existing production data, IndexedDB records, SQLite records, settings, certificates, and backups. A task is not complete until applicable releases are successfully deployed and verified.
