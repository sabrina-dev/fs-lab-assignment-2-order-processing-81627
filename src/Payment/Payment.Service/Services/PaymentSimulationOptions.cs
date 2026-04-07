namespace Payment.Service.Services;

public sealed class PaymentSimulationOptions
{
    public const string SectionName = "PaymentSimulation";

    public double ApprovalRate { get; set; } = 0.85;

    public List<string> RejectedTestCards { get; set; } = [];
}
