# Raheeq engineering rules

- Every business logic modification, settings change, bug fix, and user-facing feature must be implemented consistently across desktop and mobile.
- All business settings must be consumed from persisted configuration through shared services.
- Hardcoded operational prices, delivery fees, acquisition costs, and advertising budgets are prohibited.
- Every settings-related change requires regression tests covering persistence, propagation, historical data protection, and synchronization.
