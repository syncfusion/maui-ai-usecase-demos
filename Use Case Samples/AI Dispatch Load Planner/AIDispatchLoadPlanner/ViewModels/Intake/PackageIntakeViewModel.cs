using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Ai;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

/// <summary>
/// Page 1. Prepares packages and vehicles and starts plan generation. Shows inputs only: no assignment is
/// created here until C# has validated a plan that AI suggested.
/// </summary>
public sealed partial class PackageIntakeViewModel : ObservableObject
{
    private const string AllRoutes = "All routes";
    private const string AllTypes = "All types";

    private readonly DispatchSessionService _session;
    private readonly NavigationService _navigation;
    private readonly DispatchPlanningService _planning;
    private readonly AiConfigurationService _aiConfig;
    private readonly EligibilityValidationService _eligibility;
    private readonly ModalService _modal;
    private readonly LayoutService? _layout;
    private CancellationTokenSource? _cts;
    private List<DeliveryRoute> _knownRoutes = new();

    public PackageIntakeViewModel(
        DispatchSessionService session, NavigationService navigation, DispatchPlanningService planning,
        AiConfigurationService aiConfig, EligibilityValidationService eligibility, ModalService modal,
        LayoutService? layout = null)
    {
        _layout = layout;
        _session = session;
        _navigation = navigation;
        _planning = planning;
        _aiConfig = aiConfig;
        _eligibility = eligibility;
        _modal = modal;
        TypeLabels = new[] { AllTypes }.Concat(Enum.GetValues<PackageType>().Select(t => StatePresentation.ForPackageType(t).Text)).ToList();
        _session.Changed += (_, _) => Refresh();
        _session.SessionReset += (_, _) => OnSessionReset();
        _aiConfig.Changed += async (_, _) => IsAiConfigured = await _aiConfig.IsConfiguredAsync();
        if (_layout is not null)
            _layout.LayoutChanged += (_, _) => { OnPropertyChanged(nameof(IsDesktopLayout)); OnPropertyChanged(nameof(IsMobileLayout)); };
        Refresh();
    }

    /// <summary>Desktop when no layout service is supplied (tests); otherwise follows the window width.</summary>
    public bool IsDesktopLayout => _layout?.IsDesktopLayout ?? true;
    public bool IsMobileLayout => !IsDesktopLayout;

    public ObservableCollection<PackageRowViewModel> Packages { get; } = new();
    public ObservableCollection<VehicleRowViewModel> Vehicles { get; } = new();

    public IReadOnlyList<string> TabLabels { get; } = new[] { "Packages", "Vehicles" };
    public IReadOnlyList<string> TypeLabels { get; }
    [ObservableProperty] private IReadOnlyList<string> _routeLabels = new[] { AllRoutes };

    // ----- Filters -----
    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private int _selectedRouteIndex;
    [ObservableProperty] private int _selectedTypeIndex;
    [ObservableProperty] private string _packageSearchText = "";
    [ObservableProperty] private string _vehicleSearchText = "";

    public IntakeTab ActiveTab => SelectedTabIndex == 1 ? IntakeTab.Vehicles : IntakeTab.Packages;
    public bool IsPackagesTab => ActiveTab == IntakeTab.Packages;
    public bool IsVehiclesTab => ActiveTab == IntakeTab.Vehicles;

    partial void OnSelectedTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ActiveTab));
        OnPropertyChanged(nameof(IsPackagesTab));
        OnPropertyChanged(nameof(IsVehiclesTab));
    }
    partial void OnSelectedRouteIndexChanged(int value) => Refresh();
    partial void OnSelectedTypeIndexChanged(int value) => Refresh();
    partial void OnPackageSearchTextChanged(string value) => Refresh();
    partial void OnVehicleSearchTextChanged(string value) => Refresh();

    /// <summary>Create New Plan: nothing from the previous session may remain on screen.</summary>
    private void OnSessionReset()
    {
        _cts?.Cancel();
        ClearFilters();
        SelectedTabIndex = 0;
        ClearError();
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SelectedRouteIndex = 0;
        SelectedTypeIndex = 0;
        PackageSearchText = "";
        VehicleSearchText = "";
    }

    // ----- Empty and no-result states -----
    [ObservableProperty] private bool _hasNoPackages;
    [ObservableProperty] private bool _hasNoPackageResults;
    [ObservableProperty] private bool _hasNoVehicles;
    [ObservableProperty] private bool _hasNoVehicleResults;

    // ----- Input totals (plain figures, not KPI tiles) -----
    [ObservableProperty] private string _packagesHeader = "";
    [ObservableProperty] private string _vehiclesHeader = "";
    [ObservableProperty] private string _totalsText = "";

    // ----- Locking -----
    public bool IsInputsLocked => _session.InputsLocked;
    public string LockedMessage => DispatchSessionService.InputsLockedMessage;

    // ----- Generate -----
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasBlockMessage))] private string _generateBlockMessage = "";
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(GenerateCommand))] [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    private bool _isGenerating;
    [ObservableProperty] private bool _isAiConfigured = true;

    public bool HasBlockMessage => GenerateBlockMessage.Length > 0;
    public bool CanGenerate => !IsGenerating && !HasBlockMessage;
    public bool ShowAiBanner => !IsAiConfigured && !HasError;

    partial void OnGenerateBlockMessageChanged(string value)
    {
        OnPropertyChanged(nameof(CanGenerate));
        GenerateCommand.NotifyCanExecuteChanged();
        RetryCommand.NotifyCanExecuteChanged();
    }
    partial void OnIsGeneratingChanged(bool value) => OnPropertyChanged(nameof(CanGenerate));
    partial void OnIsAiConfiguredChanged(bool value) => OnPropertyChanged(nameof(ShowAiBanner));

    // ----- Error state (service failure, missing credentials, invalid response) -----
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError), nameof(ShowAiBanner), nameof(ShowConfigure), nameof(ShowRetry))]
    private AiFailureKind? _errorKind;
    [ObservableProperty] private string _errorTitle = "";
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private string _errorDetail = "";

    public bool HasError => ErrorKind is not null;
    public bool ShowConfigure => ErrorKind == AiFailureKind.MissingCredentials;
    public bool ShowRetry => HasError && !ShowConfigure;

    /// <summary>Loads the AI configuration state. Call when the page appears.</summary>
    [RelayCommand]
    public async Task LoadAsync() => IsAiConfigured = await _aiConfig.IsConfiguredAsync();

    [RelayCommand(CanExecute = nameof(CanGenerate))]
    private async Task GenerateAsync()
    {
        if (!CanGenerate) return;
        ClearError();
        if (!await _aiConfig.IsConfiguredAsync())
        {
            IsAiConfigured = false;
            SetError(AiFailureKind.MissingCredentials);
            return;
        }
        IsAiConfigured = true;

        IsGenerating = true;
        _cts = new CancellationTokenSource();
        try
        {
            var result = await _planning.GenerateAsync(PlanningTask.Initial, _session.Session, _cts.Token);
            if (!result.IsSuccess)
            {
                if (result.Failure!.Kind != AiFailureKind.Cancelled) SetError(result.Failure.Kind, result.Failure);
                return;
            }

            var applied = _session.ApplySuggestion(result.Value!.Assignments);
            if (!applied.IsSuccess)
            {
                SetError(AiFailureKind.InvalidResponse, new AiFailure(AiFailureKind.InvalidResponse, applied.FirstError ?? "The plan could not be applied."));
                return;
            }
            var nav = _navigation.NavigateTo(AppStep.DispatchPlanReview);
            if (!nav.IsSuccess) SetError(AiFailureKind.InvalidResponse, new AiFailure(AiFailureKind.InvalidResponse, nav.FirstError ?? "Dispatch Plan Review could not open."));
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            IsGenerating = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGenerate))]
    private Task RetryAsync() => GenerateAsync();

    [RelayCommand]
    private void CancelGenerate() => _cts?.Cancel();

    [RelayCommand]
    private void DismissError() => ClearError();

    [RelayCommand]
    private async Task ConfigureAiAsync()
    {
        var vm = new ConfigureAiViewModel(_aiConfig, _modal);
        await vm.LoadAsync();
        var result = await _modal.ShowAsync(new ModalRequest { Title = "AI configuration", Content = vm });
        IsAiConfigured = await _aiConfig.IsConfiguredAsync();
        if (result.Outcome == ModalOutcome.Primary && IsAiConfigured && ShowConfigure) ClearError();
    }

    // ----- Supporting screens -----
    [RelayCommand]
    private Task OpenPackageAsync(PackageRowViewModel? row) =>
        row is null ? Task.CompletedTask
        : _modal.ShowAsync(new ModalRequest
        {
            Title = "Package details",
            Content = new PackageEditorViewModel(_session, _modal, _eligibility, row.Package)
        });

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private Task AddPackageAsync() =>
        _modal.ShowAsync(new ModalRequest
        {
            Title = "Add package",
            Content = new PackageEditorViewModel(_session, _modal, _eligibility, null)
        });

    [RelayCommand]
    private Task OpenVehicleAsync(VehicleRowViewModel? row) =>
        row is null ? Task.CompletedTask
        : _modal.ShowAsync(new ModalRequest
        {
            Title = "Vehicle details",
            Content = new VehicleEditorViewModel(_session, _modal, row.Vehicle)
        });

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private Task AddVehicleAsync() =>
        _modal.ShowAsync(new ModalRequest
        {
            Title = "Add vehicle",
            Content = new VehicleEditorViewModel(_session, _modal, null)
        });

    public bool CanEditInputs => !_session.InputsLocked;

    // ----- Refresh -----
    private void Refresh()
    {
        var data = _session.Session;
        var routes = data.Routes;
        RebuildRouteLabels(routes);

        var routeId = SelectedRouteIndex > 0 && SelectedRouteIndex <= routes.Count ? routes[SelectedRouteIndex - 1].Id : "";
        PackageType? type = SelectedTypeIndex > 0 ? Enum.GetValues<PackageType>()[SelectedTypeIndex - 1] : null;

        var packageRows = data.Packages
            .Select(p => new PackageRowViewModel(p, routes.FirstOrDefault(r => r.Id == p.RouteId), _eligibility.GetEligibleVehicles(p, data.Vehicles).Count))
            .ToList();

        var packageQuery = packageRows.Where(r =>
            (routeId.Length == 0 || r.RouteId == routeId) &&
            (type is null || r.Type == type) &&
            Matches(PackageSearchText, r.Id, r.Destination));
        var vehicleQuery = data.Vehicles
            .Where(v => (routeId.Length == 0 || v.ServiceRouteIds.Contains(routeId)) && Matches(VehicleSearchText, v.Id, v.Name))
            .Select(v => new VehicleRowViewModel(v, routes));

        Replace(Packages, packageQuery);
        Replace(Vehicles, vehicleQuery);

        HasNoPackages = data.Packages.Count == 0;
        HasNoPackageResults = data.Packages.Count > 0 && Packages.Count == 0;
        HasNoVehicles = data.Vehicles.Count == 0;
        HasNoVehicleResults = data.Vehicles.Count > 0 && Vehicles.Count == 0;

        PackagesHeader = $"Packages ({data.Packages.Count})";
        VehiclesHeader = $"Vehicles ({data.Vehicles.Count})";
        TotalsText = $"{data.Packages.Count} packages  \u00B7  {data.Vehicles.Count} vehicles  \u00B7  " +
                     $"{DisplayText.Weight(data.Packages.Sum(p => p.WeightLb))}  \u00B7  {DisplayText.Volume(data.Packages.Sum(p => p.VolumeCuFt))}";

        GenerateBlockMessage = BuildBlockMessage(packageRows, data.Vehicles);

        OnPropertyChanged(nameof(IsInputsLocked));
        OnPropertyChanged(nameof(CanEditInputs));
        AddPackageCommand.NotifyCanExecuteChanged();
        AddVehicleCommand.NotifyCanExecuteChanged();
    }

    private static string BuildBlockMessage(IReadOnlyList<PackageRowViewModel> packages, IReadOnlyList<Vehicle> vehicles)
    {
        if (packages.Count == 0) return "Add at least one package before generating a plan.";
        if (!vehicles.Any(v => v.Status == VehicleStatus.Available)) return "Add at least one available vehicle before generating a plan.";
        var stuck = packages.Where(p => p.HasNoEligibleVehicle).Select(p => p.Id).ToList();
        return stuck.Count == 0 ? ""
            : $"{stuck.Count} package{(stuck.Count == 1 ? " has" : "s have")} no eligible vehicle ({string.Join(", ", stuck)}). Fix or remove {(stuck.Count == 1 ? "it" : "them")} to continue.";
    }

    private void RebuildRouteLabels(IReadOnlyList<DeliveryRoute> routes)
    {
        if (routes.Select(r => r.Id).SequenceEqual(_knownRoutes.Select(r => r.Id))) return;
        _knownRoutes = routes.ToList();
        RouteLabels = new[] { AllRoutes }.Concat(routes.Select(r => DisplayText.Route(r, r.Id))).ToList();
        if (SelectedRouteIndex > routes.Count) SelectedRouteIndex = 0;
    }

    private static bool Matches(string search, params string[] fields) =>
        string.IsNullOrWhiteSpace(search) || fields.Any(f => f.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items) target.Add(item);
    }

    private void ClearError()
    {
        ErrorKind = null;
        ErrorTitle = ErrorMessage = ErrorDetail = "";
    }

    private void SetError(AiFailureKind kind, AiFailure? failure = null)
    {
        ErrorKind = kind;
        ErrorDetail = kind is AiFailureKind.InvalidResponse or AiFailureKind.HttpError ? failure?.Message ?? "" : "";
        (ErrorTitle, ErrorMessage) = kind switch
        {
            AiFailureKind.MissingCredentials => ("AI credentials are not configured",
                "Add your AI endpoint, key and deployment to generate a suggested plan. Your packages and vehicles are unchanged."),
            AiFailureKind.NetworkError => ("Couldn't reach the planning service",
                "Check your connection and retry. Your packages and vehicles are unchanged."),
            AiFailureKind.Timeout => ("The planning service timed out",
                "The request took too long. Retry when you are ready. Your data is unchanged."),
            AiFailureKind.HttpError => ("The planning service returned an error" + (failure?.HttpStatus is { } s ? $" ({s})" : ""),
                "Retry, or check the AI configuration. Your data is unchanged."),
            _ => ("The suggested plan was rejected",
                "The response did not pass validation, so it was discarded and no plan was created. Retry to ask again.")
        };
    }
}
