using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

public sealed record CapacityResult(
    double UsedWeightLb, double UsedVolumeCuFt,
    double WeightPercent, double VolumePercent,
    double UtilizationPercent, CapacityState State);

public sealed class CapacityCalculationService
{
    /// <summary>Normal below 80; Near Capacity 80 to 90; Review above 90 through 100; Blocked above 100.</summary>
    public CapacityState GetState(double utilizationPercent) => utilizationPercent switch
    {
        > 100 => CapacityState.Blocked,
        > 90 => CapacityState.Review,
        >= 80 => CapacityState.NearCapacity,
        _ => CapacityState.Normal
    };

    /// <summary>Only packages assigned to the vehicle are counted; the caller excludes future-dispatch and unassigned ones.</summary>
    public CapacityResult Calculate(IEnumerable<Package> assigned, Vehicle vehicle)
    {
        double lb = 0, cuFt = 0;
        foreach (var p in assigned) { lb += p.WeightLb; cuFt += p.VolumeCuFt; }
        var weightPercent = vehicle.MaxWeightLb > 0 ? lb * 100 / vehicle.MaxWeightLb : 0;
        var volumePercent = vehicle.MaxVolumeCuFt > 0 ? cuFt * 100 / vehicle.MaxVolumeCuFt : 0;
        var utilization = Math.Max(weightPercent, volumePercent);
        return new CapacityResult(lb, cuFt, weightPercent, volumePercent, utilization, GetState(utilization));
    }
}
