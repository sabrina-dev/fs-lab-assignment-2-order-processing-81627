using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.ConfirmInventory;

public sealed record ConfirmInventoryCommand(Guid OrderId, Guid EventId, string EventType, string ReservationId) : IRequest;
