using MediatR;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.CheckoutOrder;

public sealed class CheckoutOrderCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<CheckoutOrderCommandHandler> logger)
    : IRequestHandler<CheckoutOrderCommand, CheckoutResponse>
{
    public async Task<CheckoutResponse> Handle(CheckoutOrderCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        if (request.Items.Count == 0)
        {
            throw new InvalidOperationException("At least one order item is required.");
        }

        var items = request.Items
            .Where(item => item.Quantity > 0)
            .Select(item => OrderItem.Create(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity))
            .ToList();

        if (items.Count == 0)
        {
            throw new InvalidOperationException("At least one order item with quantity greater than zero is required.");
        }

        var order = Order.Create(
            request.CustomerId,
            request.CustomerName,
            request.CustomerEmail,
            request.PaymentMethodToken,
            request.CardLast4,
            new Address(
                request.ShippingAddress.Line1,
                request.ShippingAddress.Line2,
                request.ShippingAddress.City,
                request.ShippingAddress.State,
                request.ShippingAddress.PostalCode,
                request.ShippingAddress.Country),
            items,
            request.Currency);

        order.MarkInventoryPending();

        dbContext.Orders.Add(order);

        var correlationId = order.Id.ToString();

        logger.LogInformation(
            "Order submitted. EventType {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
            nameof(OrderSubmittedIntegrationEvent),
            order.Id,
            order.CustomerId,
            correlationId);

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new OrderSubmittedIntegrationEvent
            {
                CorrelationId = correlationId,
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                TotalAmount = order.TotalAmount,
                Currency = order.Currency,
                PaymentMethodToken = request.PaymentMethodToken,
                CardLast4 = request.CardLast4,
                ShippingAddress = new ShippingAddressMessage
                {
                    Line1 = order.ShippingAddress.Line1,
                    Line2 = order.ShippingAddress.Line2,
                    City = order.ShippingAddress.City,
                    State = order.ShippingAddress.State,
                    PostalCode = order.ShippingAddress.PostalCode,
                    Country = order.ShippingAddress.Country
                },
                ShipmentItems = order.Items.Select(item => new ShipmentItemMessage
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity
                }).ToArray(),
                Items = order.Items.Select(item => new InventoryCheckItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity
                }).ToArray()
            },
            RabbitMqRoutingKeys.OrderSubmitted));

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new InventoryCheckRequestedIntegrationEvent
            {
                CorrelationId = correlationId,
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                TotalAmount = order.TotalAmount,
                Currency = order.Currency,
                PaymentMethodToken = request.PaymentMethodToken,
                CardLast4 = request.CardLast4,
                ShippingAddress = new ShippingAddressMessage
                {
                    Line1 = order.ShippingAddress.Line1,
                    Line2 = order.ShippingAddress.Line2,
                    City = order.ShippingAddress.City,
                    State = order.ShippingAddress.State,
                    PostalCode = order.ShippingAddress.PostalCode,
                    Country = order.ShippingAddress.Country
                },
                ShipmentItems = order.Items.Select(item => new ShipmentItemMessage
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity
                }).ToArray(),
                Items = order.Items.Select(item => new InventoryCheckItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity
                }).ToArray()
            },
            RabbitMqRoutingKeys.InventoryCheckRequested));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new CheckoutResponse
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status.ToString()
        };
    }
}
