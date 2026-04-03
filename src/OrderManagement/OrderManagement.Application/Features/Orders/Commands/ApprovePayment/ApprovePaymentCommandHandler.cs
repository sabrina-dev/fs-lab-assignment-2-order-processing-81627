using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.ApprovePayment;

public sealed class ApprovePaymentCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ApprovePaymentCommand>
{
    public async Task Handle(ApprovePaymentCommand command, CancellationToken cancellationToken)
    {
        if (await dbContext.InboxMessages.AnyAsync(message => message.EventId == command.EventId, cancellationToken))
        {
            return;
        }

        var order = await dbContext.Orders
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == command.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        dbContext.InboxMessages.Add(InboxMessage.Create(command.EventId, command.EventType));

        order.RecordPaymentApproved(command.PaymentReference);
        order.MarkShippingPending();

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new ShippingRequestedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                CustomerName = order.CustomerName,
                PaymentReference = command.PaymentReference,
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
    }
}
