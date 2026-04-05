# SportsStore (.NET 10) Modernisation

![CI](https://github.com/OWNER/E-Commerce_Cart_System/actions/workflows/ci.yml/badge.svg) _(replace OWNER with your GitHub user/organisation)_

## What was done
- Upgraded solution to **.NET 10** and refreshed NuGet packages.
- Integrated **Serilog** with console + rolling file sinks, structured properties, and request logging middleware.
- Added **Stripe Checkout** flow using official Stripe .NET SDK with test-key enforcement and richer payment persistence.
- Ensured GitHub Actions CI builds and tests on push/PR.

## Running locally
```bash
# set Stripe test keys (required for successful checkout)
setx Stripe__SecretKey "sk_test_..."
setx Stripe__PublishableKey "pk_test_..."

# build & test
cd SportsStore
dotnet build
cd ..
dotnet test SportsSln.sln
```

App settings use empty placeholders; secrets must come from environment variables or user secrets:
```bash
cd SportsStore
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:PublishableKey" "pk_test_..."
```

## Logging reference
- Configured in `appsettings.json` under `Serilog`.
- Logs emitted to console and `Logs/sportsstore-log-.txt` (rolling daily).
- Key events: startup, checkout start, order persistence, redirect to Stripe, validation failures, Stripe success/failure/cancel, and exceptions. Correlation ID uses `HttpContext.TraceIdentifier`.

## Stripe test flow (evidence)
1. Add items to cart, proceed to Checkout.
2. Submit shipping form; you are redirected to Stripe Checkout.
3. Use test card `4242 4242 4242 4242`, any future expiry, any CVC.
4. On success you are redirected to `/Completed` and order stores: `PaymentIntentId`, `SessionId`, `PaymentStatus`, `PaymentAmount`, `PaymentCurrency`, `PaymentCreatedAt`, `PaymentTrackingToken`.
5. Cancel flow (`Cancel`) sets `PaymentStatus = canceled`; failed/declined cards set `payment_failed`.

## CI pipeline
- Workflow: `.github/workflows/ci.yml`.
- Triggers: push and pull_request to `main`/`master`.
- Steps: checkout ? setup .NET 10 ? restore ? build ? test ? upload TRX results.

## Upgrade notes
- Target frameworks: `net10.0` for web app and tests (`SportsStore.csproj`, `SportsStore.Tests.csproj`).
- EF migrations include Stripe payment fields and enhanced payment tracking.

## How to demo quickly
- Ensure test keys set.
- `dotnet build && dotnet run` in `SportsStore`.
- Perform test payment (success and cancel) and inspect logs / Orders table for stored confirmation data.

