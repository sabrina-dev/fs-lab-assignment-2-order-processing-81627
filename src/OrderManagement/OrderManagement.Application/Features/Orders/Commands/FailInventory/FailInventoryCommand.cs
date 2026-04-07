using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.FailInventory;

public sealed record FailInventoryCommand(Guid OrderId, Guid EventId, string EventType, string Reason) : IRequest;
