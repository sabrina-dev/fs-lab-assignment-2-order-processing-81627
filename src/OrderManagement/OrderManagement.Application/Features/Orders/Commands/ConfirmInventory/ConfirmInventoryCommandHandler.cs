using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.ConfirmInventory;

public sealed class ConfirmInventoryCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ConfirmInventoryCommand>
{
    public async Task Handle(ConfirmInventoryCommand command, CancellationToken cancellationToken)
    {
        if (await dbContext.InboxMessages.AnyAsync(message => message.EventId == command.EventId, cancellationToken))
        {
            return;
        }

        var order = await dbContext.Orders
            .FirstOrDefaultAsync(entity => entity.Id == command.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        dbContext.InboxMessages.Add(InboxMessage.Create(command.EventId, command.EventType));

        order.RecordInventoryConfirmed(command.ReservationId);
        order.MarkPaymentPending();

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new PaymentProcessingRequestedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                Amount = order.TotalAmount,
                Currency = order.Currency,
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
                }).ToArray()
            },
            RabbitMqRoutingKeys.PaymentProcessingRequested));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
