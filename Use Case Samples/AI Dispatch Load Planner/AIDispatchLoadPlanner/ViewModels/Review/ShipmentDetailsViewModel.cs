using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>
/// Shipment Details, shared by Page 2 (with actions) and Page 3 (<c>isReadOnly</c>). Actions close the dialog
/// with a <see cref="ShipmentAction"/> so the caller opens the next screen; dialogs never nest.
/// </summary>
public sealed partial class ShipmentDetailsViewModel : ObservableObject
{
    private readonly ModalService _modal;

    public ShipmentDetailsViewModel(DispatchSessionService session, ModalService modal, string packageId, bool isReadOnly)
    {
        _modal = modal;
        var package = session.Session.Packages.First(p => p.Id == packageId);
        var plan = session.Plan;
        var assignment = plan?.Assignments.FirstOrDefault(a => a.PackageId == packageId);
        var vehicle = assignment?.VehicleId is { } vid ? session.Session.Vehicles.FirstOrDefault(v => v.Id == vid) : null;
        var route = session.Session.Routes.FirstOrDefault(r => r.Id == package.RouteId);

        PackageId = package.Id;
        Destination = package.Destination;
        Type = package.Type;
        WeightText = DisplayText.Weight(package.WeightLb);
        VolumeText = DisplayText.Volume(package.VolumeCuFt);
        RouteText = DisplayText.Route(route, package.RouteId);
        DeadlineText = package.ExpressDeadline is { } d ? DisplayText.Deadline(d) : "";
        HandlingNotes = package.HandlingNotes;
        Notes = package.Notes;
        VehicleText = vehicle is null ? "Not on a vehicle" : $"{vehicle.Id} \u00B7 {vehicle.Name}";
        VehicleColorToken = vehicle?.Color ?? "";
        HasVehicle = vehicle is not null;
        StopText = assignment is { Status: AssignmentStatus.Assigned } ? $"Stop {assignment.StopSequence}" : "";
        EtaText = assignment?.Eta is { } eta ? TimeFormat.Format(eta) : "";
        ExpressText = assignment?.ExpressTiming switch
        {
            ExpressTiming.OnTime => "On time",
            ExpressTiming.AtRisk => "Deadline at risk",
            ExpressTiming.Late => "Late for deadline",
            _ => ""
        };
        StatusText = assignment?.Status switch
        {
            AssignmentStatus.Assigned => "Assigned",
            AssignmentStatus.FutureDispatch => "Future dispatch: " + (assignment.FutureDispatchReason ?? "no reason recorded"),
            AssignmentStatus.Unassigned => "Unassigned",
            _ => ""
        };
        ConsiderationText = assignment?.ConsiderationText ?? "";
        IsDispatcherModified = assignment?.IsPinned == true;
        ShowActions = !isReadOnly && plan is { IsReadOnly: false };

        var ids = assignment?.AlertIds ?? Array.Empty<string>();
        Alerts = new ObservableCollection<AlertItemViewModel>(
            (plan?.Alerts ?? Array.Empty<OperationalAlert>()).Where(a => ids.Contains(a.Id)).Select(a => new AlertItemViewModel(a)));
    }

    public string PackageId { get; }
    public string Destination { get; }
    public PackageType Type { get; }
    public string WeightText { get; }
    public string VolumeText { get; }
    public string RouteText { get; }
    public string DeadlineText { get; }
    public bool HasDeadline => DeadlineText.Length > 0;
    public string HandlingNotes { get; }
    public bool HasHandlingNotes => HandlingNotes.Length > 0;
    public string Notes { get; }
    public bool HasNotes => Notes.Length > 0;
    public string VehicleText { get; }
    public string VehicleColorToken { get; }
    public bool HasVehicle { get; }
    public string StopText { get; }
    public bool HasStop => StopText.Length > 0;
    public string EtaText { get; }
    public bool HasEta => EtaText.Length > 0;
    public string ExpressText { get; }
    public bool HasExpressText => ExpressText.Length > 0;
    public string StatusText { get; }
    /// <summary>AI explanation, shown only when AI supplied one and always labelled as an AI suggestion.</summary>
    public string ConsiderationText { get; }
    public bool HasConsideration => ConsiderationText.Length > 0;
    public bool IsDispatcherModified { get; }
    public bool ShowActions { get; }
    public ObservableCollection<AlertItemViewModel> Alerts { get; }
    public bool HasAlerts => Alerts.Count > 0;

    [RelayCommand] private void Assign() => _modal.Close(ModalOutcome.Primary, ShipmentAction.Assign);
    [RelayCommand] private void Defer() => _modal.Close(ModalOutcome.Primary, ShipmentAction.Defer);
    [RelayCommand] private void ShowConsiderations() => _modal.Close(ModalOutcome.Primary, ShipmentAction.Considerations);
    [RelayCommand] private void Close() => _modal.Close(ModalOutcome.Dismissed);
}
