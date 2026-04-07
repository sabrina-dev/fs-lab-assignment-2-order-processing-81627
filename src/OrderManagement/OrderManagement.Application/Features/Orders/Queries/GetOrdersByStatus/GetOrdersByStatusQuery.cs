using MediatR;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrdersByStatus;

public sealed record GetOrdersByStatusQuery(string Status) : IRequest<IReadOnlyList<OrderDto>>;
