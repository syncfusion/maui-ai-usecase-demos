namespace AIDispatchLoadPlanner.Models;

public sealed record OperationalAlert
{
    public required string Id { get; init; }
    public AlertKind Kind { get; init; }
    public AlertSeverity Severity { get; init; }
    public string? VehicleId { get; init; }
    public string? PackageId { get; init; }
    public required string Message { get; init; }
    public bool IsBlocking => Severity == AlertSeverity.Blocking;
}
