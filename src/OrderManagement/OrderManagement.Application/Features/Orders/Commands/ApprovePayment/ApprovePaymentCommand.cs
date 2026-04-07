using MediatR;

namespace OrderManagement.Application.Features.Orders.Commands.ApprovePayment;

public sealed record ApprovePaymentCommand(Guid OrderId, Guid EventId, string EventType, string PaymentReference) : IRequest;
