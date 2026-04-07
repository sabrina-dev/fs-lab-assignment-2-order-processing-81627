using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shipping.Service.Persistence;

namespace Shipping.Service.Controllers;

[ApiController]
[Route("api/shipments")]
public sealed class ShipmentsController(ShippingDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var shipments = await dbContext.ShipmentRecords
            .AsNoTracking()
            .OrderByDescending(record => record.CreatedAtUtc)
            .Select(record => new
            {
                record.Id,
                record.OrderId,
                record.OrderNumber,
                Status = record.Status.ToString(),
                record.CarrierName,
                record.ShipmentReference,
                record.TrackingNumber,
                record.EstimatedDispatchAtUtc,
                record.FailureReason,
                record.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(shipments);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> GetByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var shipment = await dbContext.ShipmentRecords
            .AsNoTracking()
            .Include(record => record.Items)
            .FirstOrDefaultAsync(record => record.OrderId == orderId, cancellationToken);

        return shipment is null ? NotFound() : Ok(shipment);
    }
}
