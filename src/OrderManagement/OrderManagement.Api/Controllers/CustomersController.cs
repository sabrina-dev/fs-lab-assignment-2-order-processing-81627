using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Features.Orders.Queries.GetCustomerOrders;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ISender sender) : ControllerBase
{
    [HttpGet("{id:guid}/orders")]
    public async Task<IActionResult> GetOrders(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerOrdersQuery(id), cancellationToken);
        return Ok(result);
    }
}
