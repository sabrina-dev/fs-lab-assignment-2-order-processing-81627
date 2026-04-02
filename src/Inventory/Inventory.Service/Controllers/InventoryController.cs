using Inventory.Service.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Service.Controllers;

[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(InventoryDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var inventory = await dbContext.InventoryRecords
            .AsNoTracking()
            .OrderBy(record => record.ProductName)
            .Select(record => new
            {
                record.Id,
                record.Sku,
                record.ProductName,
                record.QuantityAvailable,
                record.QuantityReserved,
                record.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(inventory);
    }

    [HttpGet("reservations/{orderId:guid}")]
    public async Task<IActionResult> GetReservation(Guid orderId, CancellationToken cancellationToken)
    {
        var reservation = await dbContext.InventoryReservations
            .AsNoTracking()
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.OrderId == orderId, cancellationToken);

        return reservation is null ? NotFound() : Ok(reservation);
    }
}
