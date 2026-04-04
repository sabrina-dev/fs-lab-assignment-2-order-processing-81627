using MediatR;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrderStatus;

public sealed record GetOrderStatusQuery(Guid OrderId) : IRequest<OrderStatusDto?>;
