using System.ComponentModel.DataAnnotations;

namespace CustomerPortal.Models;

public sealed class CheckoutInputModel
{
    [Required]
    public string CustomerName { get; set; } = "Alice Smith";

    [Required]
    [EmailAddress]
    public string CustomerEmail { get; set; } = "alice@example.com";

    public string Currency { get; set; } = "USD";

    public string? PaymentMethodToken { get; set; } = "pm_test_5555";

    [Required]
    public string CardLast4 { get; set; } = "5555";

    public AddressInputModel ShippingAddress { get; set; } = new();
}
