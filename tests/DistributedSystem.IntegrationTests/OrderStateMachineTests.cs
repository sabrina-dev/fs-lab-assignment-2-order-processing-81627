using System;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;
using Xunit;

namespace DistributedSystem.IntegrationTests;

public sealed class OrderStateMachineTests
{
    [Fact]
    public void Order_Should_Reach_Completed_When_All_Steps_Succeed()
    {
        var order = CreateOrder();

        order.MarkInventoryPending();
        order.RecordInventoryConfirmed("INV-RES-001");
        order.MarkPaymentPending();
        order.RecordPaymentApproved("PAY-001");
        order.MarkShippingPending();
        order.RecordShippingCreated("SHP-001");
        order.MarkCompleted();

        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Equal("PAY-001", order.PaymentReference);
        Assert.Equal("SHP-001", order.ShipmentReference);
    }

    [Fact]
    public void Order_Should_Reach_Failed_When_Shipping_Fails()
    {
        var order = CreateOrder();

        order.MarkInventoryPending();
        order.RecordInventoryConfirmed("INV-RES-001");
        order.MarkPaymentPending();
        order.RecordPaymentApproved("PAY-001");
        order.MarkShippingPending();
        order.RecordShippingFailed("Carrier unavailable");
        order.MarkFailed("Carrier unavailable");

        Assert.Equal(OrderStatus.Failed, order.Status);
        Assert.Equal("Carrier unavailable", order.FailureReason);
    }

    private static Order CreateOrder()
    {
        return Order.Create(
            Guid.NewGuid(),
            "Alice Smith",
            "alice@example.com",
            "pm_test_5555",
            "5555",
            new Address("12 Market St", null, "Boston", "MA", "02110", "US"),
            [OrderItem.Create(Guid.NewGuid(), "Football", 49.99m, 1)],
            "USD");
    }
}
