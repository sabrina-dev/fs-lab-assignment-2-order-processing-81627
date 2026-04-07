namespace Payment.Service.Services;

public sealed class PaymentDecision
{
    public bool IsApproved { get; init; }
    public string PaymentReference { get; init; } = string.Empty;
    public string? FailureReason { get; init; }
}
