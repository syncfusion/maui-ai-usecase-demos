namespace AIDispatchLoadPlanner.Models;

public sealed record Vehicle
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>Colour token name (e.g. Blue); the UI maps it to a fixed colour.</summary>
    public string Color { get; init; } = "";
    public IReadOnlyList<string> ServiceRouteIds { get; init; } = Array.Empty<string>();
    public TimeSpan DepartureTime { get; init; }
    public double MaxWeightLb { get; init; }
    public double MaxVolumeCuFt { get; init; }
    public IReadOnlyList<VehicleCapability> Capabilities { get; init; } = Array.Empty<VehicleCapability>();
    public VehicleStatus Status { get; init; } = VehicleStatus.Available;
    public string Notes { get; init; } = "";
}
