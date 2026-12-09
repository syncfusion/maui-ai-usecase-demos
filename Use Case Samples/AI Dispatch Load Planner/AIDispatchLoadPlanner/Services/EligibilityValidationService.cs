using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

public sealed record EligibilityResult(bool IsEligible, IReadOnlyList<IneligibilityReason> Reasons, IReadOnlyList<string> Messages)
{
    public static readonly EligibilityResult Eligible = new(true, Array.Empty<IneligibilityReason>(), Array.Empty<string>());
}

/// <summary>
/// Decides which vehicles may carry a package. Eligibility is independent of current load;
/// load-dependent problems (capacity, timing) surface as alerts instead.
/// </summary>
public sealed class EligibilityValidationService
{
    public EligibilityResult Check(Package package, Vehicle vehicle)
    {
        var reasons = new List<IneligibilityReason>();
        var messages = new List<string>();

        if (vehicle.Status != VehicleStatus.Available)
        {
            reasons.Add(IneligibilityReason.VehicleNotAvailable);
            messages.Add($"{vehicle.Name} is not available for planning.");
        }
        if (!vehicle.ServiceRouteIds.Contains(package.RouteId))
        {
            reasons.Add(IneligibilityReason.RouteNotServed);
            messages.Add($"{vehicle.Name} does not serve route {package.RouteId}.");
        }
        if (package.RequiredCapability is { } needed && !vehicle.Capabilities.Contains(needed))
        {
            reasons.Add(IneligibilityReason.MissingCapability);
            messages.Add($"{vehicle.Name} cannot handle {package.Type} shipments ({needed} required).");
        }
        if (package.WeightLb > vehicle.MaxWeightLb || package.VolumeCuFt > vehicle.MaxVolumeCuFt)
        {
            reasons.Add(IneligibilityReason.ExceedsVehicleMaximum);
            messages.Add($"{package.Id} is larger than the {vehicle.Name} maximum load.");
        }

        return reasons.Count == 0 ? EligibilityResult.Eligible : new EligibilityResult(false, reasons, messages);
    }

    public bool IsEligible(Package package, Vehicle vehicle) => Check(package, vehicle).IsEligible;

    public IReadOnlyList<Vehicle> GetEligibleVehicles(Package package, IEnumerable<Vehicle> vehicles) =>
        vehicles.Where(v => IsEligible(package, v)).ToList();
}
