using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.ProcessInventoryResult;

public sealed record ProcessInventoryResultCommand(
    Guid OrderId,
    Guid CustomerId,
    Guid EventId,
    string EventType,
    bool IsSuccess,
    string? ReservationId,
    string? Reason) : IRequest;
