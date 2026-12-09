using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using AIDispatchLoadPlanner.ViewModels.Review;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Approved;

/// <summary>
/// Page 3. A read-only view of the approved plan as a flat, groupable manifest. Nothing here can change the plan;
/// the only way out is Create New Plan, which resets the session.
/// </summary>
public sealed partial class ApprovedDispatchPlanViewModel : ObservableObject
{
    private readonly DispatchSessionService _session;
    private readonly NavigationService _navigation;
    private readonly ModalService _modal;
    private readonly IManifestExporter _exporter;
    private readonly LayoutService? _layout;
    private List<ManifestRow> _allRows = new();

    public ApprovedDispatchPlanViewModel(
        DispatchSessionService session, NavigationService navigation, ModalService modal,
        IManifestExporter exporter, LayoutService? layout = null)
    {
        _session = session;
        _navigation = navigation;
        _modal = modal;
        _exporter = exporter;
        _layout = layout;

        _session.Changed += (_, _) => Refresh();
        if (_layout is not null)
            _layout.LayoutChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(IsDesktopLayout));
                OnPropertyChanged(nameof(IsMobileLayout));
                NotifyPresentation();
            };
        Refresh();
    }

    /// <summary>The rows the grid shows: the manifest after the search box is applied.</summary>
    public ObservableCollection<ManifestRow> Rows { get; } = new();

    public bool IsDesktopLayout => _layout?.IsDesktopLayout ?? true;
    public bool IsMobileLayout => !IsDesktopLayout;
    public bool NoManifest => !HasManifest;
    public bool ShowDesktop => HasManifest && IsDesktopLayout;
    public bool ShowMobile => HasManifest && IsMobileLayout;

    [ObservableProperty] private bool _hasManifest;
    [ObservableProperty] private string _approvalStamp = "";
    [ObservableProperty] private string _routeSummary = "";
    [ObservableProperty] private string _executionSummary = "";
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _dispatchingCount;
    [ObservableProperty] private int _futureCount;

    // ----- Search -----
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _hasNoResults;
    partial void OnSearchTextChanged(string value) => ApplySearch();

    [RelayCommand]
    private void ClearSearch() => SearchText = "";

    // ----- Export / print feedback -----
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasMessage))] private string _message = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(MessageSeverity))] private bool _isMessageError;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanOutput))] private bool _isBusy;

    public bool HasMessage => Message.Length > 0;
    public AlertSeverity MessageSeverity => IsMessageError ? AlertSeverity.Blocking : AlertSeverity.Info;
    public bool CanOutput => HasManifest && !IsBusy;

    [RelayCommand] private void DismissMessage() => Message = "";

    [RelayCommand(CanExecute = nameof(CanOutput))]
    private Task ExportAsync() => RunOutputAsync(_exporter.ExportExcelAsync, "Exported", "Export");

    [RelayCommand(CanExecute = nameof(CanOutput))]
    private Task PrintAsync() => RunOutputAsync(_exporter.PrintAsync, "Prepared for print", "Print");

    private async Task RunOutputAsync(Func<CancellationToken, Task<Result<string>>> action, string done, string noun)
    {
        if (!CanOutput) return;
        IsBusy = true;
        Message = "";
        try
        {
            var result = await action(CancellationToken.None);
            IsMessageError = !result.IsSuccess;
            Message = result.IsSuccess
                ? $"{done}: {result.Value}."
                : $"{noun} failed. {result.FirstError ?? "Try again."} The manifest is unchanged.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            IsMessageError = true;
            Message = $"{noun} failed. {ex.Message} The manifest is unchanged.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnIsBusyChanged(bool value)
    {
        ExportCommand.NotifyCanExecuteChanged();
        PrintCommand.NotifyCanExecuteChanged();
    }

    // ----- Row actions -----
    /// <summary>Opens Shipment Details in read-only mode (the same screen Page 2 uses, with actions hidden).</summary>
    [RelayCommand]
    private Task OpenShipmentAsync(ManifestRow? row) =>
        row is null || !HasManifest
            ? Task.CompletedTask
            : _modal.ShowAsync(new ModalRequest
            {
                Title = "Shipment Details",
                Content = new ShipmentDetailsViewModel(_session, _modal, row.PackageId, isReadOnly: true)
            });

    /// <summary>Asks for confirmation, then resets the session and returns to Package Intake.</summary>
    [RelayCommand]
    private async Task CreateNewPlanAsync()
    {
        if (!HasManifest) return;
        var result = await _modal.ShowAsync(new ModalRequest
        {
            Title = "Create New Plan",
            Content = new ConfirmationViewModel(
                "Start a new planning session?",
                "The approved plan and manifest will be cleared. Package Intake reopens with the original packages and vehicles."),
            PrimaryText = "Create New Plan",
            SecondaryText = "Cancel"
        });
        if (result.Outcome == ModalOutcome.Primary) _navigation.StartNewPlan();
    }

    // ----- Building the manifest -----
    private void Refresh()
    {
        var plan = _session.Plan;
        HasManifest = plan is { IsReadOnly: true };
        ExportCommand.NotifyCanExecuteChanged();
        PrintCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanOutput));

        if (!HasManifest)
        {
            _allRows = new List<ManifestRow>();
            ApprovalStamp = RouteSummary = ExecutionSummary = "";
            TotalCount = DispatchingCount = FutureCount = 0;
            SearchText = "";
            Message = "";
            ApplySearch();
            NotifyPresentation();
            return;
        }

        var packages = _session.Session.Packages.ToDictionary(p => p.Id);
        var routes = _session.Session.Routes.ToDictionary(r => r.Id);
        var rows = new List<ManifestRow>();

        foreach (var vp in plan!.VehiclePlans.Where(v => v.Assignments.Count > 0))
        {
            var key = VehicleGroupKey(vp);
            rows.AddRange(vp.Assignments.OrderBy(a => a.StopSequence).Select(a =>
                new ManifestRow(a, packages[a.PackageId], vp.Vehicle, key, routes.GetValueOrDefault(packages[a.PackageId].RouteId))));
        }

        var future = plan.FutureDispatch.OrderBy(a => a.PackageId, StringComparer.Ordinal).ToList();
        var futureKey = $"{ManifestRow.FutureGroupPrefix}  \u00B7  {Plural(future.Count, "shipment")}";
        rows.AddRange(future.Select(a =>
            new ManifestRow(a, packages[a.PackageId], null, futureKey, routes.GetValueOrDefault(packages[a.PackageId].RouteId))));

        _allRows = rows;
        TotalCount = rows.Count;
        DispatchingCount = rows.Count(r => r.IsDispatching);
        FutureCount = future.Count;

        var vehiclesDispatching = plan.VehiclePlans.Count(v => v.Assignments.Count > 0);
        ExecutionSummary = $"{Plural(vehiclesDispatching, "vehicle")} dispatching  \u00B7  {Plural(DispatchingCount, "shipment")} dispatching  \u00B7  {FutureCount} future dispatch";
        RouteSummary = "Routes: " + string.Join("  \u00B7  ", _session.Session.Routes
            .Select(r => (Route: r, Count: rows.Count(x => x.IsDispatching && packages[x.PackageId].RouteId == r.Id)))
            .Where(x => x.Count > 0)
            .Select(x => $"{DisplayText.Route(x.Route, x.Route.Id)} ({x.Count})"));
        ApprovalStamp = plan.ApprovedAt is { } at && plan.ApprovalId is { } id
            ? $"Approved {at.ToLocalTime():MMM d, yyyy h:mm tt}  \u00B7  ID {id.ToString("N")[..8]}"
            : "Approved";

        ApplySearch();
        NotifyPresentation();
    }

    private void ApplySearch()
    {
        var term = SearchText.Trim();
        var visible = term.Length == 0 ? _allRows : _allRows.Where(r => r.Matches(term)).ToList();
        Rows.Clear();
        foreach (var row in visible) Rows.Add(row);
        HasNoResults = HasManifest && Rows.Count == 0;
    }

    private void NotifyPresentation()
    {
        OnPropertyChanged(nameof(NoManifest));
        OnPropertyChanged(nameof(ShowDesktop));
        OnPropertyChanged(nameof(ShowMobile));
    }

    partial void OnHasManifestChanged(bool value) => NotifyPresentation();

    private static string VehicleGroupKey(VehicleLoadPlan vp) =>
        $"{vp.Vehicle.Id}  \u00B7  {vp.Vehicle.Name}  \u00B7  {Plural(vp.Assignments.Count, "shipment")}  \u00B7  " +
        $"{Math.Round(vp.UtilizationPercent):0}% {StatePresentation.ForCapacity(vp.CapacityState).Text}";

    private static string Plural(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";
}
