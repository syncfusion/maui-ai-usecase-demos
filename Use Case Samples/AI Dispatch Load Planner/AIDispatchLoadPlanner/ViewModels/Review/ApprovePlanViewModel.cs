using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

public sealed class ApprovalVehicleSummary
{
    public ApprovalVehicleSummary(VehicleLoadPlan plan)
    {
        VehicleId = plan.VehicleId;
        TitleText = $"{plan.Vehicle.Id} \u00B7 {plan.Vehicle.Name}";
        ColorToken = plan.Vehicle.Color;
        ShipmentText = plan.Assignments.Count == 1 ? "1 shipment" : $"{plan.Assignments.Count} shipments";
        CapacityState = plan.CapacityState;
        UtilizationText = $"{Math.Round(plan.UtilizationPercent):0}%";
        TimingText = $"Departs {TimeFormat.Format(plan.Vehicle.DepartureTime)} \u00B7 " +
                     (plan.DepartureReady ? "ready" : "not ready") +
                     (plan.RouteEndTime is { } e ? $" \u00B7 ends {TimeFormat.Format(e)}" : "");
    }

    public string VehicleId { get; }
    public string TitleText { get; }
    public string ColorToken { get; }
    public string ShipmentText { get; }
    public CapacityState CapacityState { get; }
    public string UtilizationText { get; }
    public string TimingText { get; }
}

/// <summary>
/// Approve Dispatch Plan: final review, then a dispatcher confirmation. C# validates again at commit time and
/// the approval id is fixed per dialog, so a double tap approves once.
/// </summary>
public sealed partial class ApprovePlanViewModel : ObservableObject
{
    private readonly DispatchSessionService _session;
    private readonly NavigationService _navigation;
    private readonly ModalService _modal;
    private readonly Guid _approvalId = Guid.NewGuid();

    public ApprovePlanViewModel(DispatchSessionService session, NavigationService navigation, ModalService modal)
    {
        _session = session;
        _navigation = navigation;
        _modal = modal;

        var plan = session.Plan!;
        Vehicles = new ObservableCollection<ApprovalVehicleSummary>(plan.VehiclePlans.Select(v => new ApprovalVehicleSummary(v)));
        Blocking = new ObservableCollection<AlertItemViewModel>(plan.Alerts.Where(a => a.IsBlocking).Select(a => new AlertItemViewModel(a)));
        Warnings = new ObservableCollection<AlertItemViewModel>(plan.Alerts.Where(a => a.Severity == AlertSeverity.Warning).Select(a => new AlertItemViewModel(a)));
        var packages = session.Session.Packages.ToDictionary(p => p.Id);
        FutureDispatch = new ObservableCollection<FutureDispatchItemViewModel>(
            plan.FutureDispatch.Select(a => new FutureDispatchItemViewModel(a, packages[a.PackageId])));
    }

    public ObservableCollection<ApprovalVehicleSummary> Vehicles { get; }
    public ObservableCollection<AlertItemViewModel> Blocking { get; }
    public ObservableCollection<AlertItemViewModel> Warnings { get; }
    public ObservableCollection<FutureDispatchItemViewModel> FutureDispatch { get; }
    public bool HasBlocking => Blocking.Count > 0;
    public bool HasWarnings => Warnings.Count > 0;
    public bool HasFuture => FutureDispatch.Count > 0;

    public string BlockMessage => HasBlocking
        ? $"Resolve {Blocking.Count} blocking issue(s) before approving."
        : "";

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanApprove))] private bool _reviewed;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanApprove))] private bool _isApproving;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";

    public bool HasError => ErrorMessage.Length > 0;
    public bool CanApprove => Reviewed && !IsApproving && !HasBlocking;

    [RelayCommand(CanExecute = nameof(CanApprove))]
    private void Approve()
    {
        if (!CanApprove) return;
        IsApproving = true;
        try
        {
            ErrorMessage = "";
            var result = _session.Approve(_approvalId);
            if (!result.IsSuccess)
            {
                ErrorMessage = string.Join(" ", result.Errors);
                return;
            }
            _modal.Close(ModalOutcome.Primary, _approvalId);
            _navigation.NavigateTo(AppStep.ApprovedDispatchPlan);
        }
        finally
        {
            IsApproving = false;
        }
    }

    partial void OnReviewedChanged(bool value) => ApproveCommand.NotifyCanExecuteChanged();
    partial void OnIsApprovingChanged(bool value) => ApproveCommand.NotifyCanExecuteChanged();

    [RelayCommand] private void Cancel() => _modal.Close(ModalOutcome.Dismissed);
}
