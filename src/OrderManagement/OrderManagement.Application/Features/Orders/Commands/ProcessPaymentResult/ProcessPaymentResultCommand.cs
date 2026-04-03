using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.ProcessPaymentResult;

public sealed record ProcessPaymentResultCommand(
    Guid OrderId,
    Guid CustomerId,
    Guid EventId,
    string EventType,
    bool IsSuccess,
    string? ReservationId,
    string? PaymentReference,
    string? Reason) : IRequest;
