using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.CreateShipment;

public sealed class CreateShipmentCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<CreateShipmentCommandHandler> logger)
    : IRequestHandler<CreateShipmentCommand, bool>
{
    public async Task<bool> Handle(CreateShipmentCommand request, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return false;
        }

        if (order.Status != OrderManagement.Domain.Enums.OrderStatus.PaymentApproved)
        {
            return false;
        }

        logger.LogInformation(
            "Creating shipment request for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} PaymentReference {PaymentReference} CorrelationId {CorrelationId}",
            order.Id,
            order.CustomerId,
            nameof(ShippingRequestedIntegrationEvent),
            request.PaymentReference,
            order.Id);

        order.MarkShippingPending();

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new ShippingRequestedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                ReservationId = order.InventoryReservationId,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                PaymentReference = request.PaymentReference,
                Address = new ShippingAddressMessage
                {
                    Line1 = order.ShippingAddress.Line1,
                    Line2 = order.ShippingAddress.Line2,
                    City = order.ShippingAddress.City,
                    State = order.ShippingAddress.State,
                    PostalCode = order.ShippingAddress.PostalCode,
                    Country = order.ShippingAddress.Country
                },
                Items = order.Items.Select(item => new ShipmentItemMessage
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity
                }).ToArray()
            },
            RabbitMqRoutingKeys.ShippingRequested));

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
