using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence;

public static class OrderManagementDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, bool seedDemoData)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        if (!seedDemoData || await dbContext.Products.AnyAsync())
        {
            return;
        }

        dbContext.Customers.AddRange(
            new CustomerReadModel
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                Name = "Alice Smith",
                Email = "alice@example.com",
                IsActive = true
            },
            new CustomerReadModel
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                Name = "Brian Stone",
                Email = "brian@example.com",
                IsActive = true
            });

        dbContext.Products.AddRange(
            new ProductReadModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Sku = "BALL-001",
                Name = "Football",
                Price = 49.99m,
                AvailableQuantity = 25,
                IsActive = true
            },
            new ProductReadModel
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Sku = "BOOT-002",
                Name = "Running Shoes",
                Price = 99.99m,
                AvailableQuantity = 12,
                IsActive = true
            },
            new ProductReadModel
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Sku = "JERSEY-003",
                Name = "Training Jersey",
                Price = 29.99m,
                AvailableQuantity = 40,
                IsActive = true
            });

        await dbContext.SaveChangesAsync();
    }
}
