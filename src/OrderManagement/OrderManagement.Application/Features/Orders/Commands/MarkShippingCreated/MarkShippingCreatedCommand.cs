using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.MarkShippingCreated;

public sealed record MarkShippingCreatedCommand(Guid OrderId, Guid CustomerId, Guid EventId, string EventType, string ShipmentReference, string? PaymentReference, string? ReservationId) : IRequest;
