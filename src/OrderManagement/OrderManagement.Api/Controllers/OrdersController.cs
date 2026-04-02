using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Features.Orders.Commands.CancelOrder;
using OrderManagement.Application.Features.Orders.Commands.CheckoutOrder;
using OrderManagement.Application.Features.Orders.Dtos;
using OrderManagement.Application.Features.Orders.Queries.GetCustomerOrders;
using OrderManagement.Application.Features.Orders.Queries.GetDashboardSummary;
using OrderManagement.Application.Features.Orders.Queries.GetOrderById;
using OrderManagement.Application.Features.Orders.Queries.GetOrders;
using OrderManagement.Application.Features.Orders.Queries.GetOrdersByStatus;
using OrderManagement.Application.Features.Orders.Queries.GetOrderStatus;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CheckoutOrderCommand(request), cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = result.OrderId }, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetOrdersQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{id:guid}/status")]
    [ProducesResponseType(typeof(OrderStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderStatusQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(string status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrdersByStatusQuery(status), cancellationToken);
        return Ok(result);
    }

    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetDashboardSummary(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDashboardSummaryQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromQuery] string? reason, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CancelOrderCommand(id, string.IsNullOrWhiteSpace(reason) ? "Cancelled by user" : reason), cancellationToken);
        return result ? NoContent() : NotFound();
    }
}
