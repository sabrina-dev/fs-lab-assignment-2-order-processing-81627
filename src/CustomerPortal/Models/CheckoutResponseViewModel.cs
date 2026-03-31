namespace CustomerPortal.Models;

public sealed class CheckoutResponseViewModel
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
