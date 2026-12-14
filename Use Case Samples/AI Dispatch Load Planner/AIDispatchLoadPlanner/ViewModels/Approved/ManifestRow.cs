using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.ViewModels.Approved;

/// <summary>
/// One shipment in the approved manifest. Flat and read-only so SfDataGrid can group, sort and filter on it.
/// Every row has a type, including Standard.
/// </summary>
public sealed class ManifestRow
{
    public const string FutureGroupPrefix = "Withheld for Future Dispatch";
    public const string DispatchingStatus = "Dispatching";
    public const string FutureStatus = "Future Dispatch";

    private static readonly DateTime TimeBase = new(2000, 1, 1);

    public ManifestRow(ShipmentAssignment assignment, Package package, Vehicle? vehicle, string groupKey, DeliveryRoute? route)
    {
        PackageId = package.Id;
        Destination = package.Destination;
        Type = package.Type;
        TypeText = StatePresentation.ForPackageType(package.Type).Text;
        RouteLabel = DisplayText.Route(route, package.RouteId);
        WeightLb = package.WeightLb;
        VolumeCuFt = package.VolumeCuFt;
        DeadlineTime = package.ExpressDeadline is { } d ? TimeBase + d : null;
        IsDispatching = assignment.Status == AssignmentStatus.Assigned && vehicle is not null;
        VehicleId = IsDispatching ? vehicle!.Id : null;
        VehicleColorToken = IsDispatching ? vehicle!.Color : "";
        AssignedVehicle = groupKey;
        StopSequence = IsDispatching ? assignment.StopSequence : 0;
        EtaTime = IsDispatching && assignment.Eta is { } eta ? TimeBase + eta : null;
        Status = IsDispatching ? DispatchingStatus : FutureStatus;
        Reason = IsDispatching ? "" : assignment.FutureDispatchReason ?? "";
        ExpressTiming = assignment.ExpressTiming;
        ConsiderationText = assignment.ConsiderationText ?? "";
        AutomationName = IsDispatching
            ? $"{package.Id}, {package.Destination}, {TypeText}, {Status}, stop {StopSequence} on {vehicle!.Name}"
            : $"{package.Id}, {package.Destination}, {TypeText}, {Status}. {Reason}";
    }

    public string PackageId { get; }
    public string Destination { get; }
    public PackageType Type { get; }
    public string TypeText { get; }
    public string RouteLabel { get; }
    public double WeightLb { get; }
    public double VolumeCuFt { get; }
    public DateTime? DeadlineTime { get; }
    public string DeadlineDisplay => DeadlineTime is { } deadline ? TimeFormat.Format(deadline.TimeOfDay) : "-";
    public bool IsDispatching { get; }
    public string? VehicleId { get; }
    public string VehicleColorToken { get; }
    /// <summary>The grid's group key. Carries the vehicle, its shipment count and capacity state as text.</summary>
    public string AssignedVehicle { get; }
    /// <summary>1-based stop on the vehicle; 0 for future-dispatch shipments.</summary>
    public int StopSequence { get; }
    public DateTime? EtaTime { get; }
    public string Status { get; }
    public string Reason { get; }
    public string ReasonDisplay => string.IsNullOrWhiteSpace(Reason) ? "-" : Reason;
    public ExpressTiming ExpressTiming { get; }
    public string ConsiderationText { get; }
    public string AutomationName { get; }

    /// <summary>Compact "Status" cell for the mobile grid: the status, plus the reason for held shipments.</summary>
    public string StatusDetail => IsDispatching
        ? EtaTime is { } eta ? $"{Status}  \u00B7  ETA {TimeFormat.Format(eta.TimeOfDay)}" : Status
        : string.IsNullOrWhiteSpace(Reason) ? Status : $"{Status}  \u00B7  {Reason}";

    public bool Matches(string search) =>
        PackageId.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Destination.Contains(search, StringComparison.OrdinalIgnoreCase)
        || TypeText.Contains(search, StringComparison.OrdinalIgnoreCase)
        || RouteLabel.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Status.Contains(search, StringComparison.OrdinalIgnoreCase)
        || AssignedVehicle.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Reason.Contains(search, StringComparison.OrdinalIgnoreCase);
}
