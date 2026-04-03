using MediatR;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Commands.CheckoutOrder;

public sealed record CheckoutOrderCommand(CheckoutRequest Request) : IRequest<CheckoutResponse>;
