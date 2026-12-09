using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

public enum IntakeTab { Packages, Vehicles }

public sealed record RouteFilterOption(string RouteId, string Label);

/// <summary>One package row. Inputs only: no assignment or planning result is ever shown on this page.</summary>
public sealed class PackageRowViewModel
{
    public PackageRowViewModel(Package package, DeliveryRoute? route, int eligibleVehicleCount)
    {
        Package = package;
        EligibleVehicleCount = eligibleVehicleCount;
        RouteLabel = DisplayText.Route(route, package.RouteId);
    }

    public Package Package { get; }
    public int EligibleVehicleCount { get; }
    public string Id => Package.Id;
    public string Destination => Package.Destination;
    public PackageType Type => Package.Type;
    public string TypeText => StatePresentation.ForPackageType(Package.Type).Text;
    public string WeightText => DisplayText.Weight(Package.WeightLb);
    public string VolumeText => DisplayText.Volume(Package.VolumeCuFt);
    public string RouteLabel { get; }
    public string RouteId => Package.RouteId;
    public bool HasDeadline => Package.ExpressDeadline is not null;
    public string DeadlineText => Package.ExpressDeadline is { } d ? DisplayText.Deadline(d) : "";
    public bool HasNoEligibleVehicle => EligibleVehicleCount == 0;
    public string NoEligibleText => "No eligible vehicle";
    public string Summary => $"{Destination} \u00B7 {RouteId} \u00B7 {WeightText}";
    public string MetricsText => $"{WeightText} \u00B7 {VolumeText}";
    public string AutomationName =>
        $"{Id}, {Destination}, {TypeText}, {WeightText}, {VolumeText}, route {RouteLabel}" +
        (HasDeadline ? $", Express {DeadlineText}" : "") + (HasNoEligibleVehicle ? ", no eligible vehicle" : "");
}

public sealed class VehicleRowViewModel
{
    public VehicleRowViewModel(Vehicle vehicle, IReadOnlyList<DeliveryRoute> routes)
    {
        Vehicle = vehicle;
        RoutesText = string.Join(", ", vehicle.ServiceRouteIds.Select(id => DisplayText.Route(routes.FirstOrDefault(r => r.Id == id), id)));
        CapabilityLabels = vehicle.Capabilities.Select(DisplayText.Capability).ToList();
    }

    public Vehicle Vehicle { get; }
    public string Id => Vehicle.Id;
    public string Name => Vehicle.Name;
    public string ColorToken => Vehicle.Color;
    public string RoutesText { get; }
    public string DepartureText => DisplayText.Departure(Vehicle.DepartureTime);
    public string CapacityText => DisplayText.Capacity(Vehicle.MaxWeightLb, Vehicle.MaxVolumeCuFt);
    public IReadOnlyList<string> CapabilityLabels { get; }
    public string CapabilitiesText => CapabilityLabels.Count == 0 ? "No special capabilities" : string.Join(", ", CapabilityLabels);
    public bool IsPlannable => Vehicle.Status == VehicleStatus.Available;
    public string StatusText => DisplayText.Status(Vehicle.Status);
    public bool HasStatusNote => !IsPlannable;
    public string Summary => $"{RoutesText} \u00B7 {DepartureText}";
    public string AutomationName =>
        $"{Id}, {Name}, {RoutesText}, {DepartureText}, {CapacityText}, {CapabilitiesText}, {StatusText}";
}
