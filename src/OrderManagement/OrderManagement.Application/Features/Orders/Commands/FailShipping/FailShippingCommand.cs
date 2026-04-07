using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.FailShipping;

public sealed record FailShippingCommand(Guid OrderId, Guid CustomerId, Guid EventId, string EventType, string Reason, string? PaymentReference, string? ReservationId) : IRequest;
