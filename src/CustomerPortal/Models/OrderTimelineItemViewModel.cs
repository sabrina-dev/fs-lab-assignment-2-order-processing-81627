namespace CustomerPortal.Models;

public sealed class OrderTimelineItemViewModel
{
    public string Status { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTimeOffset ChangedAtUtc { get; set; }
}
