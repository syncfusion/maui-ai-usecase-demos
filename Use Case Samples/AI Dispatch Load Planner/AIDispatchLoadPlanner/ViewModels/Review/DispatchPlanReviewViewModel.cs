using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Ai;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>
/// Page 2. Shows the C#-calculated plan per vehicle and lets the dispatcher change it. Every change goes through
/// <see cref="DispatchSessionService"/>, which recalculates; this class only mirrors results and opens dialogs.
/// </summary>
public sealed partial class DispatchPlanReviewViewModel : ObservableObject
{
    private readonly DispatchSessionService _session;
    private readonly NavigationService _navigation;
    private readonly DispatchPlanningService _planning;
    private readonly AiConfigurationService _aiConfig;
    private readonly PlanValidationService _validation;
    private readonly ModalService _modal;
    private readonly LayoutService? _layout;
    private CancellationTokenSource? _cts;
    private string? _reorderVehicleId;
    private List<string> _pendingOrder = new();
    private readonly ReviewCommands _commands;

    public DispatchPlanReviewViewModel(
        DispatchSessionService session, NavigationService navigation, DispatchPlanningService planning,
        AiConfigurationService aiConfig, PlanValidationService validation, ModalService modal, LayoutService? layout = null)
    {
        _session = session;
        _navigation = navigation;
        _planning = planning;
        _aiConfig = aiConfig;
        _validation = validation;
        _modal = modal;
        _layout = layout;

        _commands = new ReviewCommands
        {
            Open = OpenShipmentCommand, Assign = AssignCommand, Defer = DeferCommand, Considerations = ConsiderationsCommand,
            MoveUp = MoveUpCommand, MoveDown = MoveDownCommand, UndoDefer = UndoDeferCommand,
            ReviewAttention = ReviewAttentionCommand, SelectVehicle = SelectVehicleCommand
        };
        _session.Changed += (_, _) => Refresh();
        if (_layout is not null)
        {
            _layout.LayoutChanged += (_, _) => { OnPropertyChanged(nameof(IsDesktopLayout)); OnPropertyChanged(nameof(IsMobileLayout)); NotifyPresentation(); };
            _layout.WidthChanged += (_, _) => OnPropertyChanged(nameof(PanelWidth));
        }
        Refresh();
    }

    public ObservableCollection<VehiclePanelViewModel> Panels { get; } = new();
    public ObservableCollection<AttentionItemViewModel> Attention { get; } = new();
    public ObservableCollection<FutureDispatchItemViewModel> FutureDispatch { get; } = new();

    public bool IsDesktopLayout => _layout?.IsDesktopLayout ?? true;

    /// <summary>Equal panel width on the desktop workspace; below 300 dp each the workspace scrolls sideways instead.</summary>
    public double PanelWidth
    {
        get
        {
            const double minimum = 300, gap = 12, padding = 32;
            var count = Math.Max(Panels.Count, 1);
            var available = (_layout?.Width ?? 1280) - padding - gap * (count - 1);
            return Math.Max(minimum, Math.Floor(available / count));
        }
    }
    public bool IsMobileLayout => !IsDesktopLayout;

    // Which presentation is on screen. Both are bound to the same state.
    public bool NoPlan => !HasPlan;
    public bool ShowDesktop => HasPlan && IsDesktopLayout;
    public bool ShowMobile => HasPlan && IsMobileLayout;
    public bool ShowApprove => HasPlan && !IsReadOnly;
    public bool IsNotReordering => !IsReorderMode;
    private void NotifyPresentation()
    {
        OnPropertyChanged(nameof(NoPlan));
        OnPropertyChanged(nameof(ShowDesktop));
        OnPropertyChanged(nameof(ShowMobile));
        OnPropertyChanged(nameof(ShowApprove));
        OnPropertyChanged(nameof(IsNotReordering));
    }

    [ObservableProperty] private bool _hasPlan;
    [ObservableProperty] private VehiclePanelViewModel? _selectedPanel;
    [ObservableProperty] private PlanState _planState;
    [ObservableProperty] private StateVisual _planStateVisual = StatePresentation.ForPlanState(PlanState.SuggestedPlanReady);
    [ObservableProperty] private int _blockingCount;
    [ObservableProperty] private int _warningCount;
    [ObservableProperty] private string _countsText = "";
    [ObservableProperty] private bool _canApprove;
    [ObservableProperty] private string _approveHint = "";
    [ObservableProperty] private bool _isReadOnly;
    [ObservableProperty] private bool _hasAttention;
    [ObservableProperty] private bool _hasFuture;
    [ObservableProperty] private string _attentionHeader = "";
    [ObservableProperty] private string _futureHeader = "";

    // Short, non-AI feedback after a dispatcher action fails (for example an ineligible move).
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasActionMessage))] private string _actionMessage = "";
    public bool HasActionMessage => ActionMessage.Length > 0;

    // Reorder Stops mode (mobile): changes stay local until Done.
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSelectVehicle))] private bool _isReorderMode;
    public bool CanSelectVehicle => !IsReorderMode;
    public bool CanReorder => !IsReadOnly && SelectedPanel is { Shipments.Count: > 1 };

    // Alternative plan generation.
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanGenerateAlternative))] private bool _isGenerating;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] [NotifyPropertyChangedFor(nameof(ShowConfigure))] [NotifyPropertyChangedFor(nameof(ShowRetry))] private AiFailureKind? _errorKind;
    [ObservableProperty] private string _errorTitle = "";
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private string _errorDetail = "";
    public bool HasError => ErrorKind is not null;
    public bool ShowConfigure => ErrorKind == AiFailureKind.MissingCredentials;
    public bool ShowRetry => ErrorKind is not null && ErrorKind != AiFailureKind.MissingCredentials;
    public bool CanGenerateAlternative => HasPlan && !IsReadOnly && !IsGenerating && !IsReorderMode;

    partial void OnIsReadOnlyChanged(bool value) { GenerateAlternativeCommand.NotifyCanExecuteChanged(); NotifyPresentation(); }
    partial void OnIsGeneratingChanged(bool value) => GenerateAlternativeCommand.NotifyCanExecuteChanged();
    partial void OnIsReorderModeChanged(bool value) { GenerateAlternativeCommand.NotifyCanExecuteChanged(); NotifyPresentation(); }
    partial void OnSelectedPanelChanged(VehiclePanelViewModel? value) => OnPropertyChanged(nameof(CanReorder));

    // ------------------------------------------------------------------ refresh

    private void Refresh()
    {
        var plan = _session.Plan;
        HasPlan = plan is not null;
        OnPropertyChanged(nameof(CanGenerateAlternative));
        NotifyPresentation();
        if (plan is null)
        {
            Panels.Clear(); Attention.Clear(); FutureDispatch.Clear();
            SelectedPanel = null;
            HasAttention = HasFuture = false;
            IsReorderMode = false;
            CanApprove = false;
            return;
        }

        var packages = _session.Session.Packages.ToDictionary(p => p.Id);
        var alertedPackages = plan.Alerts.Where(a => a.PackageId is not null).Select(a => a.PackageId!).ToHashSet();
        var previousSelection = SelectedPanel?.VehicleId;

        Panels.Clear();
        foreach (var vp in plan.VehiclePlans)
        {
            var byId = vp.Assignments.ToDictionary(a => a.PackageId);
            var order = IsReorderMode && vp.VehicleId == _reorderVehicleId ? _pendingOrder : vp.Assignments.Select(a => a.PackageId).ToList();
            var rows = order.Select((id, i) => new ShipmentRowViewModel(
                byId[id] with { StopSequence = i + 1 }, packages[id], i, order.Count, alertedPackages.Contains(id),
                _commands, IsReorderMode, plan.IsReadOnly)).ToList();
            var considerations = vp.Assignments.Where(a => !string.IsNullOrWhiteSpace(a.ConsiderationText))
                .Select(a => $"{a.PackageId}: {a.ConsiderationText}").ToList();
            var routeLabel = string.Join(", ", vp.Vehicle.ServiceRouteIds.Select(id =>
                DisplayText.Route(_session.Session.Routes.FirstOrDefault(r => r.Id == id), id)));
            var stops = _session.Session.Packages.Count(p => vp.Vehicle.ServiceRouteIds.Contains(p.RouteId));
            Panels.Add(new VehiclePanelViewModel(vp, routeLabel, rows, considerations, stops, _commands));
        }

        SelectedPanel = Panels.FirstOrDefault(p => p.VehicleId == previousSelection) ?? Panels.FirstOrDefault();
        foreach (var p in Panels) p.IsSelected = ReferenceEquals(p, SelectedPanel);

        PlanState = plan.PlanState;
        PlanStateVisual = StatePresentation.ForPlanState(plan.PlanState);
        BlockingCount = plan.BlockingCount;
        WarningCount = plan.WarningCount;
        CountsText = $"Blocking {BlockingCount} \u00B7 Warnings {WarningCount}";
        IsReadOnly = plan.IsReadOnly;

        var approval = _validation.ValidateForApproval(plan);
        CanApprove = approval.IsSuccess && !IsReorderMode;
        ApproveHint = approval.IsSuccess ? ""
            : plan.BlockingCount > 0 ? $"Resolve {plan.BlockingCount} blocking issue(s) before approving."
            : approval.FirstError ?? "The plan is not ready for approval.";
        if (IsReorderMode) ApproveHint = "Finish reordering stops to approve.";

        Attention.Clear();
        foreach (var alert in plan.Alerts.Where(a => a.IsBlocking)) Attention.Add(new AttentionItemViewModel(alert, _commands));
        HasAttention = Attention.Count > 0;
        AttentionHeader = $"Shipments Needing Attention ({Attention.Count})";

        FutureDispatch.Clear();
        foreach (var a in plan.FutureDispatch.OrderBy(a => a.PackageId, StringComparer.Ordinal))
            FutureDispatch.Add(new FutureDispatchItemViewModel(a, packages[a.PackageId], _commands, plan.IsReadOnly));
        HasFuture = FutureDispatch.Count > 0;
        FutureHeader = $"Future dispatch ({FutureDispatch.Count})";
        OnPropertyChanged(nameof(CanReorder));
        OnPropertyChanged(nameof(PanelWidth));
    }

    // ------------------------------------------------------------------ selection and stop order

    [RelayCommand]
    private void SelectVehicle(VehiclePanelViewModel? panel)
    {
        if (panel is null || IsReorderMode) return;
        SelectedPanel = panel;
        foreach (var p in Panels) p.IsSelected = ReferenceEquals(p, panel);
    }

    [RelayCommand] private void MoveUp(ShipmentRowViewModel? row) => Move(row, -1);
    [RelayCommand] private void MoveDown(ShipmentRowViewModel? row) => Move(row, +1);

    private void Move(ShipmentRowViewModel? row, int delta)
    {
        if (row is null || IsReadOnly) return;
        ActionMessage = "";
        if (IsReorderMode)
        {
            if (row.VehicleId != _reorderVehicleId) return;
            var index = _pendingOrder.IndexOf(row.PackageId);
            var target = index + delta;
            if (index < 0 || target < 0 || target >= _pendingOrder.Count) return;
            _pendingOrder.RemoveAt(index);
            _pendingOrder.Insert(target, row.PackageId);
            Refresh();
            return;
        }
        var result = _session.MoveStop(row.PackageId, row.StopSequence + delta);
        if (!result.IsSuccess) ActionMessage = result.FirstError ?? "The stop could not be moved.";
    }

    [RelayCommand]
    private void StartReorder()
    {
        if (!CanReorder || SelectedPanel is null) return;
        _reorderVehicleId = SelectedPanel.VehicleId;
        _pendingOrder = SelectedPanel.Shipments.Select(s => s.PackageId).ToList();
        IsReorderMode = true;
        Refresh();
    }

    [RelayCommand]
    private void DoneReorder()
    {
        if (!IsReorderMode || _reorderVehicleId is null) return;
        var vehicleId = _reorderVehicleId;
        var order = _pendingOrder.ToList();
        IsReorderMode = false;
        _reorderVehicleId = null;
        var result = _session.Reorder(vehicleId, order);
        if (!result.IsSuccess) ActionMessage = result.FirstError ?? "The new order could not be applied.";
        Refresh();
    }

    [RelayCommand]
    private void CancelReorder()
    {
        IsReorderMode = false;
        _reorderVehicleId = null;
        Refresh();
    }

    // ------------------------------------------------------------------ dispatcher dialogs

    [RelayCommand] private Task OpenShipmentAsync(ShipmentRowViewModel? row) => row is null ? Task.CompletedTask : ShowShipmentAsync(row.PackageId);
    [RelayCommand] private Task AssignAsync(ShipmentRowViewModel? row) => row is null ? Task.CompletedTask : ShowAssignAsync(row.PackageId);
    [RelayCommand] private Task DeferAsync(ShipmentRowViewModel? row) => row is null ? Task.CompletedTask : ShowDeferAsync(row.PackageId);
    [RelayCommand] private Task ConsiderationsAsync(ShipmentRowViewModel? row) => row is null ? Task.CompletedTask : ShowConsiderationsAsync(row.PackageId);

    [RelayCommand]
    private Task ReviewAttentionAsync(AttentionItemViewModel? item)
    {
        if (item is null) return Task.CompletedTask;
        if (item.PackageId is not null) return ShowShipmentAsync(item.PackageId);
        var panel = Panels.FirstOrDefault(p => p.VehicleId == item.VehicleId);
        if (panel is not null) SelectVehicle(panel);
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void UndoDefer(FutureDispatchItemViewModel? item)
    {
        if (item is null) return;
        ActionMessage = "";
        var result = _session.UndoDefer(item.PackageId);
        if (!result.IsSuccess) ActionMessage = result.FirstError ?? "The shipment could not be restored.";
    }

    private async Task ShowShipmentAsync(string packageId)
    {
        if (_session.Plan is null) return;
        var result = await _modal.ShowAsync(new ModalRequest
        {
            Title = "Shipment Details",
            Content = new ShipmentDetailsViewModel(_session, _modal, packageId, isReadOnly: false)
        });
        if (result is { Outcome: ModalOutcome.Primary, Value: ShipmentAction action })
        {
            switch (action)
            {
                case ShipmentAction.Assign: await ShowAssignAsync(packageId); break;
                case ShipmentAction.Defer: await ShowDeferAsync(packageId); break;
                case ShipmentAction.Considerations: await ShowConsiderationsAsync(packageId); break;
            }
        }
    }

    private async Task ShowAssignAsync(string packageId)
    {
        if (_session.Plan is not { IsReadOnly: false }) return;
        await _modal.ShowAsync(new ModalRequest
        {
            Title = "Assign to Another Vehicle",
            Content = new AssignVehicleViewModel(_session, _modal, packageId)
        });
    }

    private async Task ShowDeferAsync(string packageId)
    {
        if (_session.Plan is not { IsReadOnly: false }) return;
        await _modal.ShowAsync(new ModalRequest
        {
            Title = "Mark for Future Dispatch",
            Content = new DeferShipmentViewModel(_session, _modal, packageId)
        });
    }

    private async Task ShowConsiderationsAsync(string packageId)
    {
        if (_session.Plan is null) return;
        await _modal.ShowAsync(new ModalRequest
        {
            Title = "Planning Considerations",
            Content = new PlanningConsiderationsViewModel(_session, _planning, packageId)
        });
    }

    // ------------------------------------------------------------------ approval

    [RelayCommand]
    private Task OpenApproveAsync()
    {
        if (!CanApprove || _session.Plan is null) return Task.CompletedTask;
        return _modal.ShowAsync(new ModalRequest
        {
            Title = "Approve Dispatch Plan",
            Content = new ApprovePlanViewModel(_session, _navigation, _modal)
        });
    }

    // ------------------------------------------------------------------ alternative plan

    [RelayCommand(CanExecute = nameof(CanGenerateAlternative))]
    private async Task GenerateAlternativeAsync()
    {
        if (!CanGenerateAlternative) return;
        ClearError();
        if (!await _aiConfig.IsConfiguredAsync())
        {
            SetError(new AiFailure(AiFailureKind.MissingCredentials, "AI is not configured."));
            return;
        }

        IsGenerating = true;
        _cts = new CancellationTokenSource();
        SuggestedPlan? suggestion = null;
        PlanPreview? preview = null;
        try
        {
            var result = await _planning.GenerateAsync(PlanningTask.Alternative, _session.Session, _cts.Token);
            if (!result.IsSuccess)
            {
                if (result.Failure!.Kind != AiFailureKind.Cancelled) SetError(result.Failure);
                return;
            }
            suggestion = result.Value!;
            var previewed = _session.PreviewSuggestion(suggestion.Assignments);
            if (!previewed.IsSuccess)
            {
                SetError(new AiFailure(AiFailureKind.InvalidResponse, previewed.FirstError ?? "The alternative plan could not be previewed."));
                return;
            }
            preview = previewed.Value!;
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            IsGenerating = false;
        }

        // Nothing has changed yet. The dispatcher decides; C# applies.
        var decision = await _modal.ShowAsync(new ModalRequest
        {
            Title = "Alternative Plan",
            Content = new AlternativePlanViewModel(_modal, preview!, suggestion!.Summary)
        });
        if (decision.Outcome == ModalOutcome.Primary)
        {
            var applied = _session.ApplySuggestion(suggestion.Assignments);
            if (!applied.IsSuccess) ActionMessage = applied.FirstError ?? "The alternative plan could not be applied.";
        }
    }

    [RelayCommand] private void CancelGeneration() => _cts?.Cancel();

    [RelayCommand]
    private async Task ConfigureAiAsync()
    {
        var vm = new Intake.ConfigureAiViewModel(_aiConfig, _modal);
        await vm.LoadAsync();
        await _modal.ShowAsync(new ModalRequest { Title = "AI configuration", Content = vm });
    }

    [RelayCommand]
    private void DismissError() => ClearError();

    [RelayCommand] private void DismissActionMessage() => ActionMessage = "";

    private void SetError(AiFailure failure)
    {
        ErrorKind = failure.Kind;
        (ErrorTitle, ErrorMessage, ErrorDetail) = AiFailureText.Describe(failure, "Your current plan is unchanged.");
    }

    private void ClearError()
    {
        ErrorKind = null;
        ErrorTitle = ErrorMessage = ErrorDetail = "";
    }
}
