using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

public sealed partial class AssignOptionViewModel : ObservableObject
{
    public AssignOptionViewModel(ReassignOption option)
    {
        Option = option;
        VehicleId = option.Vehicle.Id;
        TitleText = $"{option.Vehicle.Id} \u00B7 {option.Vehicle.Name}";
        ColorToken = option.Vehicle.Color;
        CapacityAfter = option.CapacityAfter;
        CapacityAfterText = $"{Math.Round(option.UtilizationAfterPercent):0}% after move";
        RouteText = option.RouteText;
        CapabilityText = option.CapabilityText;
        TimingText = (option.EtaAfter is { } eta ? "ETA " + TimeFormat.Format(eta) : "No ETA") +
            (option.EtaChangeMinutes is { } m ? (m >= 0 ? $" (+{m} min)" : $" ({m} min)") : "") +
            " \u00B7 " + (option.DepartureReadyAfter ? "ready to depart" : "not ready by departure");
        WarningText = option.WouldCreateBlockingIssue
            ? $"Would leave {option.BlockingAlertsAfter} blocking issue(s) on this vehicle."
            : "";
        AutomationName = $"{TitleText}, {StatePresentation.ForCapacity(option.CapacityAfter).Text} {CapacityAfterText}, {TimingText}";
    }

    public ReassignOption Option { get; }
    public string VehicleId { get; }
    public string TitleText { get; }
    public string ColorToken { get; }
    public CapacityState CapacityAfter { get; }
    public string CapacityAfterText { get; }
    public string RouteText { get; }
    public string CapabilityText { get; }
    public string TimingText { get; }
    public string WarningText { get; }
    public bool HasWarning => WarningText.Length > 0;
    public string AutomationName { get; }

    [ObservableProperty] private bool _isSelected;
}

/// <summary>Assign to Another Vehicle: eligible alternatives only, with the C#-calculated impact of each.</summary>
public sealed partial class AssignVehicleViewModel : ObservableObject
{
    private readonly DispatchSessionService _session;
    private readonly ModalService _modal;

    public AssignVehicleViewModel(DispatchSessionService session, ModalService modal, string packageId)
    {
        _session = session;
        _modal = modal;
        PackageId = packageId;
        var package = session.Session.Packages.First(p => p.Id == packageId);
        Heading = $"{package.Id} \u00B7 {package.Destination}";
        Options = new ObservableCollection<AssignOptionViewModel>(session.GetReassignOptions(packageId).Select(o => new AssignOptionViewModel(o)));
    }

    public string PackageId { get; }
    public string Heading { get; }
    public ObservableCollection<AssignOptionViewModel> Options { get; }
    public bool HasOptions => Options.Count > 0;
    public bool HasNoOptions => Options.Count == 0;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanConfirm))] private AssignOptionViewModel? _selected;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";

    public bool CanConfirm => Selected is not null;
    public bool HasError => ErrorMessage.Length > 0;

    partial void OnSelectedChanged(AssignOptionViewModel? value)
    {
        foreach (var o in Options) o.IsSelected = ReferenceEquals(o, value);
    }

    [RelayCommand]
    private void Select(AssignOptionViewModel? option) => Selected = option;

    [RelayCommand]
    private void Confirm()
    {
        if (Selected is null) return;
        var result = _session.Reassign(PackageId, Selected.VehicleId);
        if (!result.IsSuccess) { ErrorMessage = result.FirstError ?? "The shipment could not be moved."; return; }
        _modal.Close(ModalOutcome.Primary, Selected.VehicleId);
    }

    [RelayCommand] private void Cancel() => _modal.Close(ModalOutcome.Dismissed);
}
