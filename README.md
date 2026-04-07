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

## Distributed order processing
- Services added under `src/OrderManagement`, `src/Inventory`, `src/Payment`, and `src/Shipping`.
- RabbitMQ is the async backbone for the checkout workflow.
- Order Management owns order state; Inventory, Payment, and Shipping publish outcome events.

### Distributed stack with Docker
```bash
docker compose -f deploy/docker-compose/docker-compose.yml up --build
```

Endpoints after startup:
- RabbitMQ management: `http://localhost:15672`
- Order Management API: `http://localhost:5214`
- Inventory Service: `http://localhost:5179`
- Payment Service: `http://localhost:5088`
- Shipping Service: `http://localhost:5098`
- Customer Portal (Blazor): `http://localhost:5114`
- Admin Dashboard (React): `http://localhost:5180`

### Manual distributed verification
Use `src/OrderManagement/OrderManagement.Api/OrderManagement.Api.http` to:
- list products
- submit checkout
- poll order state

### Automated distributed verification
Run the PowerShell verification script after the services are up:
```powershell
pwsh ./scripts/verify-distributed-flow.ps1
```

The script:
- waits for all four services to become healthy
- submits a checkout request
- polls `GET /api/orders/{id}/status`
- fetches inventory, payment, and shipment records for the same order
- prints whether the simulated workflow completed or failed

Optional environment variables:
- `ORDER_API_BASE_URL`
- `INVENTORY_BASE_URL`
- `PAYMENT_BASE_URL`
- `SHIPPING_BASE_URL`

### Frontend projects
- `src/CustomerPortal` is the official customer-facing UI for the assignment and contains the interactive Blazor customer portal with product browsing, product details, cart, checkout, order confirmation, my orders, and order tracking pages.
- `src/AdminDashboard` contains the React operations dashboard with status filtering, failed-orders view, order details, dashboard summary cards, and explicit inventory/payment operational details.

The legacy `SportsStore` MVC application remains in the repository as reference/legacy functionality, but the assignment customer experience is implemented in `src/CustomerPortal`.

Run locally:
```bash
dotnet run --project src/CustomerPortal/CustomerPortal.csproj
```

```bash
cd src/AdminDashboard
npm install
npm run dev
```

### Distributed tests
```bash
dotnet test tests/DistributedSystem.IntegrationTests/DistributedSystem.IntegrationTests.csproj
```

These tests currently validate:
- order state transitions in the domain model
- integration contracts carrying the required shipping/tracking data

### Architecture overview
- `OrderManagement.Api` is the workflow owner and official order-state authority.
- `Inventory.Service` consumes `OrderSubmitted`, validates stock, simulates reservation, and emits inventory outcomes.
- `Payment.Service` consumes `InventoryConfirmed`, simulates approvals/rejections, and emits payment outcomes.
- `Shipping.Service` consumes `PaymentApproved`, creates shipment references, and emits shipment outcomes.
- `CustomerPortal` is a Blazor customer experience for catalog, cart, checkout, confirmation, my orders, and tracking.
- `AdminDashboard` is a React operations dashboard for status filtering, failed orders, explicit inventory/payment details, and detailed order inspection.

### Event flow
1. Customer submits checkout through `CustomerPortal`.
2. `OrderManagement.Api` stores the order, marks it `Submitted` then `InventoryPending`, and publishes `OrderSubmitted` plus `InventoryCheckRequested`.
3. `Inventory.Service` consumes `OrderSubmitted`, validates/reserves stock, and publishes `InventoryCheckCompleted` plus `InventoryConfirmed` or `InventoryFailed`.
4. `OrderManagement.Api` processes the inventory result, marks the order `InventoryConfirmed` or `Failed`, and publishes `PaymentProcessingRequested` when successful.
5. `Payment.Service` consumes `InventoryConfirmed`, simulates payment, and publishes `PaymentProcessed` plus `PaymentApproved` or `PaymentRejected`.
6. `OrderManagement.Api` processes the payment result, marks the order `PaymentApproved` or `Failed`, and drives `CreateShipmentCommand`, which publishes `ShippingRequested`.
7. `Shipping.Service` consumes `PaymentApproved`, creates a shipment, generates tracking/dispatch data, and publishes `ShippingCreated` or `ShippingFailed`.
8. `OrderManagement.Api` marks the order `Completed` or `Failed` and publishes the terminal integration event.

### Service responsibilities
- `OrderManagement.Api`: order persistence, order status history, CQRS handlers, outbox, workflow consumers, dashboard queries.
- `Inventory.Service`: consumes `OrderSubmitted`, manages inventory records, simulates reservation, and handles idempotent inventory processing.
- `Payment.Service`: consumes `InventoryConfirmed`, applies payment simulation and test-card rejection rules, and handles idempotent payment processing.
- `Shipping.Service`: consumes `PaymentApproved`, creates shipments, estimates dispatch, generates tracking numbers, and handles idempotent shipment processing.
- `CustomerPortal`: customer-facing ordering and order tracking.
- `AdminDashboard`: operational monitoring, status filtering, failed-order triage, and explicit inventory/payment visibility.

### Assumptions and limitations
- Distributed services use a shared SQL Server container in `deploy/docker-compose/docker-compose.yml`, while each service keeps its own logical database and creates it on startup with `EnsureCreatedAsync`.
- Some compatibility events are emitted alongside rubric-named events to preserve the current worker implementations while matching the assignment terminology.
- Customer and product master data are represented as read models/snapshots for the distributed demo.
- The verification script expects the services to already be running.

