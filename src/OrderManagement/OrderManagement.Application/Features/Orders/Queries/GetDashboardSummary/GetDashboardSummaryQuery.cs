using MediatR;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery() : IRequest<DashboardSummaryDto>;
