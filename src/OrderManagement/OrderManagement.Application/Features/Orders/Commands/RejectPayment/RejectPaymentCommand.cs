using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.RejectPayment;

public sealed record RejectPaymentCommand(
    Guid OrderId,
    Guid EventId,
    string EventType,
    string Reason,
    string? PaymentReference) : IRequest;
