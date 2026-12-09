using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>Everything the review pages show for one vehicle. A snapshot of C# results; rebuilt after each change.</summary>
public sealed partial class VehiclePanelViewModel : ObservableObject
{
    public VehiclePanelViewModel(
        VehicleLoadPlan plan, string routeLabel, IReadOnlyList<ShipmentRowViewModel> shipments,
        IReadOnlyList<string> considerations, int totalRouteStops, ReviewCommands? commands = null)
    {
        Commands = commands;
        Plan = plan;
        var v = plan.Vehicle;
        VehicleId = v.Id;
        Name = v.Name;
        ColorToken = v.Color;
        TitleText = $"{v.Id} \u00B7 {v.Name}";
        RouteText = string.Join(", ", v.ServiceRouteIds);
        StatusText = DisplayText.Status(v.Status);
        CapacityState = plan.CapacityState;
        UtilizationText = $"{Math.Round(plan.UtilizationPercent):0}%";
        UtilizationPercent = plan.UtilizationPercent;
        WeightGaugeValue = Math.Clamp(plan.WeightPercent, 0, 100);
        VolumeGaugeValue = Math.Clamp(plan.VolumePercent, 0, 100);
        WeightText = $"{DisplayText.Weight(plan.UsedWeightLb)} of {DisplayText.Weight(v.MaxWeightLb)} ({Math.Round(plan.WeightPercent):0}%)";
        VolumeText = $"{DisplayText.Volume(plan.UsedVolumeCuFt)} of {DisplayText.Volume(v.MaxVolumeCuFt)} ({Math.Round(plan.VolumePercent):0}%)";
        LoadingCompleteText = "Loading complete " + TimeFormat.Format(plan.LoadingCompleteTime);
        DepartureText = "Departs " + TimeFormat.Format(v.DepartureTime);
        DepartureReady = plan.DepartureReady;
        DepartureStatusText = plan.DepartureReady ? "Ready to depart" : "Not ready by departure";
        RouteEndText = plan.RouteEndTime is { } end ? "Route ends " + TimeFormat.Format(end) : "No stops assigned";
        CapabilitiesText = v.Capabilities.Count == 0 ? "No special capabilities" : string.Join(", ", v.Capabilities.Select(DisplayText.Capability));
        Capabilities = v.Capabilities.Select(DisplayText.Capability).ToList();

        Alerts = new ObservableCollection<AlertItemViewModel>(
            plan.Alerts.OrderByDescending(a => a.Severity).ThenBy(a => a.Id, StringComparer.Ordinal).Select(a => new AlertItemViewModel(a)));
        Shipments = new ObservableCollection<ShipmentRowViewModel>(shipments);
        ShipmentCountText = shipments.Count == 1 ? "1 shipment" : $"{shipments.Count} shipments";

        var routeMismatches = plan.Alerts.Count(a => a.Kind == AlertKind.Route);
        RouteAssessmentText = $"{routeLabel} \u00B7 {ShipmentCountText}" +
            (routeMismatches == 0 ? " \u00B7 every stop is on a served route" : $" \u00B7 {routeMismatches} stop(s) off route");

        var changed = shipments.Count(s => s.IsModified);
        AdjustmentsText = changed == 0 ? "No dispatcher changes" : $"Dispatcher changes on this vehicle: {changed}";

        Considerations = considerations;
        TotalRouteStops = totalRouteStops;
        SelectorText = $"{v.Id} \u00B7 {UtilizationText}";
        AutomationName = $"{TitleText}, {StatePresentation.ForCapacity(plan.CapacityState).Text} {UtilizationText}, {ShipmentCountText}" +
                         (plan.HasBlockingAlert ? ", has blocking issues" : "");
    }

    /// <summary>Row height used by the shipments list; the panel sizes the list to its rows so the panel scrolls once.</summary>
    public const double ShipmentRowHeight = 124;
    public const double CompactRowHeight = 84;

    public ReviewCommands? Commands { get; }
    public double ShipmentsHeight => Math.Max(1, Shipments.Count) * ShipmentRowHeight;
    public double CompactShipmentsHeight => Math.Max(1, Shipments.Count) * CompactRowHeight;
    public VehicleLoadPlan Plan { get; }
    public string VehicleId { get; }
    public string Name { get; }
    public string ColorToken { get; }
    public string TitleText { get; }
    public string RouteText { get; }
    public string StatusText { get; }
    public CapacityState CapacityState { get; }
    public string UtilizationText { get; }
    public double UtilizationPercent { get; }
    public double WeightGaugeValue { get; }
    public double VolumeGaugeValue { get; }
    public string WeightText { get; }
    public string VolumeText { get; }
    public string LoadingCompleteText { get; }
    public string DepartureText { get; }
    public bool DepartureReady { get; }
    public string DepartureStatusText { get; }
    public string RouteEndText { get; }
    public string CapabilitiesText { get; }
    public IReadOnlyList<string> Capabilities { get; }
    public ObservableCollection<AlertItemViewModel> Alerts { get; }
    public bool HasAlerts => Alerts.Count > 0;
    public string AlertsHeader => Alerts.Count == 0 ? "No alerts" : $"Alerts ({Alerts.Count})";
    public ObservableCollection<ShipmentRowViewModel> Shipments { get; }
    public string ShipmentCountText { get; }
    public bool HasShipments => Shipments.Count > 0;
    public bool HasNoShipments => Shipments.Count == 0;
    public string RouteAssessmentText { get; }
    public string AdjustmentsText { get; }
    public IReadOnlyList<string> Considerations { get; }
    public bool HasConsiderations => Considerations.Count > 0;
    public int TotalRouteStops { get; }
    public string SelectorText { get; }
    public string AutomationName { get; }

    [ObservableProperty] private bool _isSelected;
}
