namespace Payment.Service.Persistence;

public static class PaymentDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }
}
