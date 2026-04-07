namespace Shipping.Service.Persistence;

public static class ShippingDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }
}
