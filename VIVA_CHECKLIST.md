# Viva / Integrity Checklist

- **Branch naming**: `initials-feature-description` (e.g., `jd-stripe-integration`). Create a new branch at least every 96 hours of active work.
- **Commit messages**: include the student's **full name** in every commit message (e.g., `Add Stripe service - Jane Doe`).
- **Cadence**: push commits at least every 48 hours; avoid last-minute single commits.
- **Lab attendance**: confirm attendance at the introductory lab (note in README or commit message if required by assessor).
- **Evidence to show in viva**:
  - Successful GitHub Actions run for the branch (build + tests).
  - Demonstrable Stripe test checkout (success, cancel, failure) with logs and order payment fields populated.
  - Logging samples showing startup, order persistence, redirect, payment success/failure/cancel, validation errors, and exceptions.
- **Configuration hygiene**: no API keys in source control; use environment variables or user secrets for `Stripe:SecretKey` and `Stripe:PublishableKey` (test keys only).
