using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrderById;

public sealed class GetOrderByIdQueryHandler(IApplicationDbContext dbContext, IMapper mapper)
    : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto?>
{
    public async Task<OrderDetailsDto?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(entity => entity.Items)
            .Include(entity => entity.StatusHistory)
            .FirstOrDefaultAsync(entity => entity.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        var result = mapper.Map<OrderDetailsDto>(order);
        result.InventoryReservationId = order.InventoryReservationId;
        result.PaymentReference = order.PaymentReference;
        result.ShipmentReference = order.ShipmentReference;
        result.InventoryStatus = ResolveInventoryStatus(order);
        result.PaymentStatus = ResolvePaymentStatus(order);
        result.ShippingStatus = ResolveShippingStatus(order);
        result.History = order.StatusHistory
            .OrderBy(entry => entry.ChangedAtUtc)
            .Select(mapper.Map<OrderStatusHistoryDto>)
            .ToList();
        result.Items = order.Items
            .Select(mapper.Map<OrderItemDto>)
            .ToList();

        return result;
    }

    private static string ResolveInventoryStatus(OrderManagement.Domain.Entities.Order order)
    {
        var statuses = order.StatusHistory.Select(entry => entry.Status).ToHashSet();
        if (statuses.Contains(OrderStatus.InventoryFailed))
        {
            return "Failed";
        }

        if (statuses.Contains(OrderStatus.InventoryConfirmed))
        {
            return "Confirmed";
        }

        return statuses.Contains(OrderStatus.InventoryPending) ? "Pending" : "NotStarted";
    }

    private static string ResolvePaymentStatus(OrderManagement.Domain.Entities.Order order)
    {
        var statuses = order.StatusHistory.Select(entry => entry.Status).ToHashSet();
        if (statuses.Contains(OrderStatus.PaymentFailed))
        {
            return "Failed";
        }

        if (statuses.Contains(OrderStatus.PaymentApproved))
        {
            return "Approved";
        }

        return statuses.Contains(OrderStatus.PaymentPending) ? "Pending" : "NotStarted";
    }

    private static string ResolveShippingStatus(OrderManagement.Domain.Entities.Order order)
    {
        var statuses = order.StatusHistory.Select(entry => entry.Status).ToHashSet();
        if (statuses.Contains(OrderStatus.ShippingFailed))
        {
            return "Failed";
        }

        if (statuses.Contains(OrderStatus.ShippingCreated) || statuses.Contains(OrderStatus.Completed))
        {
            return "Created";
        }

        return statuses.Contains(OrderStatus.ShippingPending) ? "Pending" : "NotStarted";
    }
}
