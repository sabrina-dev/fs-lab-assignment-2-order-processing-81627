using System;
using OrderManagement.Contracts.Events;
using Xunit;

namespace DistributedSystem.IntegrationTests;

public sealed class WorkflowContractsTests
{
    [Fact]
    public void PaymentApproved_Should_Carry_Shipping_Context()
    {
        var message = new PaymentApprovedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "ORD-001",
            PaymentReference = "PAY-001",
            CustomerId = Guid.NewGuid(),
            CustomerName = "Alice Smith",
            ShippingAddress = new ShippingAddressMessage
            {
                Line1 = "12 Market St",
                City = "Boston",
                State = "MA",
                PostalCode = "02110",
                Country = "US"
            },
            Items =
            [
                new ShipmentItemMessage
                {
                    ProductId = Guid.NewGuid(),
                    ProductName = "Football",
                    Quantity = 1
                }
            ]
        };

        Assert.Equal("ORD-001", message.OrderNumber);
        Assert.Equal("Alice Smith", message.CustomerName);
        Assert.Equal("US", message.ShippingAddress.Country);
        Assert.Single(message.Items);
    }

    [Fact]
    public void ShippingCreated_Should_Carry_Tracking_And_Dispatch()
    {
        var dispatchAt = DateTimeOffset.UtcNow.AddHours(6);

        var message = new ShippingCreatedIntegrationEvent
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = "ORD-002",
            ShipmentReference = "SHP-001",
            TrackingNumber = "TRK-1234567890",
            EstimatedDispatchAtUtc = dispatchAt
        };

        Assert.Equal("TRK-1234567890", message.TrackingNumber);
        Assert.Equal(dispatchAt, message.EstimatedDispatchAtUtc);
    }
}
