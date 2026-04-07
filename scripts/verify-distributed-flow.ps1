$ErrorActionPreference = "Stop"

$orderApiBaseUrl = if ($env:ORDER_API_BASE_URL) { $env:ORDER_API_BASE_URL } else { "http://localhost:5214" }
$inventoryBaseUrl = if ($env:INVENTORY_BASE_URL) { $env:INVENTORY_BASE_URL } else { "http://localhost:5179" }
$paymentBaseUrl = if ($env:PAYMENT_BASE_URL) { $env:PAYMENT_BASE_URL } else { "http://localhost:5088" }
$shippingBaseUrl = if ($env:SHIPPING_BASE_URL) { $env:SHIPPING_BASE_URL } else { "http://localhost:5098" }

function Wait-ForHealthyService {
    param(
        [string] $Name,
        [string] $Url,
        [int] $TimeoutSeconds = 60
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $Url -Method Get -TimeoutSec 5
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 300) {
                Write-Host "[ok] $Name healthy at $Url"
                return
            }
        }
        catch {
            Start-Sleep -Seconds 2
        }
    }

    throw "Timed out waiting for $Name health endpoint at $Url"
}

Wait-ForHealthyService -Name "Order API" -Url "$orderApiBaseUrl/health"
Wait-ForHealthyService -Name "Inventory Service" -Url "$inventoryBaseUrl/health"
Wait-ForHealthyService -Name "Payment Service" -Url "$paymentBaseUrl/health"
Wait-ForHealthyService -Name "Shipping Service" -Url "$shippingBaseUrl/health"

$checkoutBody = @{
    customerId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
    customerName = "Alice Smith"
    customerEmail = "alice@example.com"
    currency = "USD"
    paymentMethodToken = "pm_test_5555"
    cardLast4 = "5555"
    shippingAddress = @{
        line1 = "12 Market St"
        line2 = $null
        city = "Boston"
        state = "MA"
        postalCode = "02110"
        country = "US"
    }
    items = @(
        @{
            productId = "11111111-1111-1111-1111-111111111111"
            productName = "Football"
            unitPrice = 49.99
            quantity = 1
        },
        @{
            productId = "22222222-2222-2222-2222-222222222222"
            productName = "Running Shoes"
            unitPrice = 99.99
            quantity = 1
        }
    )
} | ConvertTo-Json -Depth 10

Write-Host "Submitting checkout request..."
$checkoutResponse = Invoke-RestMethod -Uri "$orderApiBaseUrl/api/orders/checkout" -Method Post -ContentType "application/json" -Body $checkoutBody

$orderId = $checkoutResponse.orderId
if (-not $orderId) {
    throw "Checkout did not return an orderId."
}

Write-Host "Order created: $orderId"

$terminalStatuses = @("Completed", "Failed")
$deadline = (Get-Date).AddMinutes(2)
$lastStatus = $null

while ((Get-Date) -lt $deadline) {
    $statusResponse = Invoke-RestMethod -Uri "$orderApiBaseUrl/api/orders/$orderId/status" -Method Get
    $lastStatus = $statusResponse.status
    Write-Host "Current order status: $lastStatus"

    if ($terminalStatuses -contains $lastStatus) {
        break
    }

    Start-Sleep -Seconds 3
}

if (-not ($terminalStatuses -contains $lastStatus)) {
    throw "Order $orderId did not reach a terminal state within the timeout."
}

$orderDetails = Invoke-RestMethod -Uri "$orderApiBaseUrl/api/orders/$orderId" -Method Get
$inventoryReservation = Invoke-RestMethod -Uri "$inventoryBaseUrl/api/inventory/reservations/$orderId" -Method Get
$paymentRecord = Invoke-RestMethod -Uri "$paymentBaseUrl/api/payments/$orderId" -Method Get -ErrorAction SilentlyContinue
$shipmentRecord = Invoke-RestMethod -Uri "$shippingBaseUrl/api/shipments/$orderId" -Method Get -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "Distributed flow result"
Write-Host "- Order status: $($orderDetails.status)"
Write-Host "- Failure reason: $($orderDetails.failureReason)"
Write-Host "- Inventory status: $($inventoryReservation.status)"

if ($paymentRecord) {
    Write-Host "- Payment status: $($paymentRecord.status)"
    Write-Host "- Payment reference: $($paymentRecord.paymentReference)"
}

if ($shipmentRecord) {
    Write-Host "- Shipment status: $($shipmentRecord.status)"
    Write-Host "- Tracking number: $($shipmentRecord.trackingNumber)"
}

if ($orderDetails.status -eq "Completed") {
    Write-Host "Workflow completed successfully."
}
else {
    Write-Host "Workflow ended in failure as part of simulation rules."
}
