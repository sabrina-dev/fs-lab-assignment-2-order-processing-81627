namespace Shipping.Service.Services;

public sealed class ShippingSimulationOptions
{
    public const string SectionName = "ShippingSimulation";

    public string CarrierName { get; set; } = "DemoCarrier";

    public int DispatchLeadHours { get; set; } = 6;

    public List<string> FailureCountries { get; set; } = [];
}
