namespace AIDispatchLoadPlanner.Models;

/// <summary>Computed per-vehicle view of a plan. Never edited directly.</summary>
public sealed record VehicleLoadPlan
{
    public required Vehicle Vehicle { get; init; }
    /// <summary>Assigned shipments in stop order.</summary>
    public IReadOnlyList<ShipmentAssignment> Assignments { get; init; } = Array.Empty<ShipmentAssignment>();
    public double UsedWeightLb { get; init; }
    public double UsedVolumeCuFt { get; init; }
    public double WeightPercent { get; init; }
    public double VolumePercent { get; init; }
    public double UtilizationPercent { get; init; }
    public CapacityState CapacityState { get; init; }
    public TimeSpan LoadingCompleteTime { get; init; }
    public bool DepartureReady { get; init; }
    public TimeSpan? RouteEndTime { get; init; }
    public IReadOnlyList<OperationalAlert> Alerts { get; init; } = Array.Empty<OperationalAlert>();
    public IReadOnlyDictionary<PackageType, int> CountsByType { get; init; } = new Dictionary<PackageType, int>();

    public string VehicleId => Vehicle.Id;
    public bool HasBlockingAlert => Alerts.Any(a => a.IsBlocking);
}
