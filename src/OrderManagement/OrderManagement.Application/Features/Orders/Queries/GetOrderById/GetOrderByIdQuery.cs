using MediatR;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrderById;

public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDetailsDto?>;
