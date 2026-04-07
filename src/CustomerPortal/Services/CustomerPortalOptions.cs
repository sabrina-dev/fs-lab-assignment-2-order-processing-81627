namespace CustomerPortal.Services;

public sealed class CustomerPortalOptions
{
    public const string SectionName = "OrderApi";

    public string BaseUrl { get; set; } = "http://localhost:5214";

    public Guid DemoCustomerId { get; set; } = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
}
