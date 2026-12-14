namespace AIDispatchLoadPlanner.Models;

public sealed record Package
{
    public required string Id { get; init; }
    public required string Destination { get; init; }
    public double WeightLb { get; init; }
    public double VolumeCuFt { get; init; }
    public PackageType Type { get; init; }
    public required string RouteId { get; init; }
    /// <summary>Drive minutes from the distribution center along the route; drives travel time.</summary>
    public int DepthMinutes { get; init; }
    /// <summary>Required when <see cref="Type"/> is Express.</summary>
    public TimeSpan? ExpressDeadline { get; init; }
    public string HandlingNotes { get; init; } = "";
    public string Notes { get; init; } = "";

    /// <summary>The vehicle capability this package requires, if any.</summary>
    public VehicleCapability? RequiredCapability => Type switch
    {
        PackageType.Fragile => VehicleCapability.FragileHandling,
        PackageType.Heavy => VehicleCapability.HeavyLift,
        PackageType.Refrigerated => VehicleCapability.Refrigeration,
        _ => null
    };
}
