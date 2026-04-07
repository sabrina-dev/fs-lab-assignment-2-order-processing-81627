namespace OrderManagement.Domain.Enums;

public enum OrderStatus
{
    Submitted = 1,
    InventoryPending = 2,
    InventoryConfirmed = 3,
    InventoryFailed = 4,
    PaymentPending = 5,
    PaymentApproved = 6,
    PaymentFailed = 7,
    ShippingPending = 8,
    ShippingCreated = 9,
    ShippingFailed = 10,
    Completed = 11,
    Failed = 12
}
