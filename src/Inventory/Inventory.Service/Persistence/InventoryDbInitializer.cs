using Inventory.Service.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Service.Persistence;

public static class InventoryDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger, bool seedDemoData)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        if (!seedDemoData || await dbContext.InventoryRecords.AnyAsync())
        {
            return;
        }

        dbContext.InventoryRecords.AddRange(
            new InventoryRecord
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Sku = "BALL-001",
                ProductName = "Football",
                QuantityAvailable = 25,
                QuantityReserved = 0,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            },
            new InventoryRecord
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Sku = "BOOT-002",
                ProductName = "Running Shoes",
                QuantityAvailable = 12,
                QuantityReserved = 0,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            },
            new InventoryRecord
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Sku = "JERSEY-003",
                ProductName = "Training Jersey",
                QuantityAvailable = 40,
                QuantityReserved = 0,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });

        await dbContext.SaveChangesAsync();
        logger.LogInformation("Seeded demo inventory records.");
    }
}
