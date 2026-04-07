using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Features.Products.Queries.GetProducts;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductsQuery(), cancellationToken);
        return Ok(result);
    }
}
