using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payment.Service.Persistence;

namespace Payment.Service.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(PaymentDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var payments = await dbContext.PaymentRecords
            .AsNoTracking()
            .OrderByDescending(record => record.CreatedAtUtc)
            .Select(record => new
            {
                record.Id,
                record.OrderId,
                record.OrderNumber,
                Status = record.Status.ToString(),
                record.Amount,
                record.Currency,
                record.PaymentReference,
                record.FailureReason,
                record.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(payments);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> GetByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var payment = await dbContext.PaymentRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(record => record.OrderId == orderId, cancellationToken);

        return payment is null ? NotFound() : Ok(payment);
    }
}
