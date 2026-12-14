using System.Globalization;
using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services.Presentation;

/// <summary>US display formats: pounds, cubic feet, 12-hour time.</summary>
public static class DisplayText
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string Weight(double lb) => lb.ToString("#,0.##", Invariant) + " lb";
    public static string Volume(double cuFt) => cuFt.ToString("#,0.##", Invariant) + " cu ft";
    public static string Capacity(double lb, double cuFt) => $"{Weight(lb)} / {Volume(cuFt)}";
    public static string Route(DeliveryRoute? route, string fallbackId) => route is null ? fallbackId : $"{route.Id} {route.Name}";
    public static string Departure(TimeSpan time) => "Departs " + TimeFormat.Format(time);
    public static string Deadline(TimeSpan time) => "by " + TimeFormat.Format(time);

    public static string Capability(VehicleCapability capability) => capability switch
    {
        VehicleCapability.FragileHandling => "Fragile handling",
        VehicleCapability.HeavyLift => "Heavy lift",
        VehicleCapability.Refrigeration => "Refrigeration",
        _ => capability.ToString()
    };

    public static string Status(VehicleStatus status) => status switch
    {
        VehicleStatus.Available => "Available",
        VehicleStatus.InService => "In service (not planned)",
        VehicleStatus.Unavailable => "Unavailable (not planned)",
        _ => status.ToString()
    };
}
