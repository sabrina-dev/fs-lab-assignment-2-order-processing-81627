using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.CreateShipment;

public sealed record CreateShipmentCommand(Guid OrderId, string PaymentReference) : IRequest<bool>;
