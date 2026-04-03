namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class DashboardSummaryDto
{
    public int TotalOrders { get; set; }

    public int CompletedOrders { get; set; }

    public int FailedOrders { get; set; }

    public int PendingOrders { get; set; }

    public Dictionary<string, int> OrdersByStatus { get; set; } = [];
}
