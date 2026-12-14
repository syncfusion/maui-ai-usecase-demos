using System.Globalization;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

/// <summary>Package Details (view, inline edit, inline delete confirmation) and Add Package.</summary>
public sealed partial class PackageEditorViewModel : EditorViewModelBase
{
    private readonly EligibilityValidationService _eligibility;
    private Package? _original;

    /// <param name="package">The package to show, or null to add a new one.</param>
    public PackageEditorViewModel(
        DispatchSessionService session, ModalService modal, EligibilityValidationService eligibility, Package? package)
        : base(session, modal, package is null ? EditorMode.Add : EditorMode.View)
    {
        _eligibility = eligibility;
        _original = package;
        TypeOptions = Enum.GetValues<PackageType>();
        RouteOptions = session.Session.Routes.ToList();
        LoadFields();
    }

    public IReadOnlyList<PackageType> TypeOptions { get; }
    public IReadOnlyList<DeliveryRoute> RouteOptions { get; }

    public override string Title => IsAdd ? "Add package" : IsEditing ? $"Edit {_original!.Id}" : _original!.Id;
    public override string DeleteQuestion => $"Delete {_original?.Id}? This removes it from the planning inputs.";

    [ObservableProperty] private string _id = "";
    [ObservableProperty] private string _destination = "";
    [ObservableProperty] private string _weightText = "";
    [ObservableProperty] private string _volumeText = "";
    [ObservableProperty] private string _depthText = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsExpress))] private PackageType _selectedType;
    [ObservableProperty] private DeliveryRoute? _selectedRoute;
    [ObservableProperty] private string _deadlineText = "";
    [ObservableProperty] private string _handlingNotes = "";
    [ObservableProperty] private string _notes = "";

    [ObservableProperty] private string _idError = "";
    [ObservableProperty] private string _destinationError = "";
    [ObservableProperty] private string _weightError = "";
    [ObservableProperty] private string _volumeError = "";
    [ObservableProperty] private string _depthError = "";
    [ObservableProperty] private string _routeError = "";
    [ObservableProperty] private string _deadlineError = "";

    public bool IsExpress => SelectedType == PackageType.Express;

    // Read-only display of the saved package.
    public Package? Original => _original;
    public PackageType OriginalType => _original?.Type ?? PackageType.Standard;
    public string DestinationDisplay => _original?.Destination ?? "";
    public string WeightDisplay => _original is null ? "" : DisplayText.Weight(_original.WeightLb);
    public string VolumeDisplay => _original is null ? "" : DisplayText.Volume(_original.VolumeCuFt);
    public string RouteDisplay => _original is null ? "" : DisplayText.Route(RouteOptions.FirstOrDefault(r => r.Id == _original.RouteId), _original.RouteId);
    public string DepthDisplay => _original is null ? "" : $"{_original.DepthMinutes} min from the Dallas DC";
    public bool HasDeadline => _original?.ExpressDeadline is not null;
    public string DeadlineDisplay => _original?.ExpressDeadline is { } d ? TimeFormat.Format(d) : "";
    public string HandlingDisplay => string.IsNullOrWhiteSpace(_original?.HandlingNotes) ? "None" : _original!.HandlingNotes;
    public string NotesDisplay => string.IsNullOrWhiteSpace(_original?.Notes) ? "None" : _original!.Notes;

    public string EligibleVehiclesText
    {
        get
        {
            if (_original is null) return "";
            var eligible = _eligibility.GetEligibleVehicles(_original, Session.Session.Vehicles);
            return eligible.Count == 0 ? "No eligible vehicle" : string.Join(", ", eligible.Select(v => v.Id));
        }
    }

    protected override void LoadFields()
    {
        var p = _original;
        Id = p?.Id ?? Session.NextPackageId();
        Destination = p?.Destination ?? "";
        WeightText = p is null ? "" : p.WeightLb.ToString("0.##", CultureInfo.InvariantCulture);
        VolumeText = p is null ? "" : p.VolumeCuFt.ToString("0.##", CultureInfo.InvariantCulture);
        DepthText = p is null ? "" : p.DepthMinutes.ToString(CultureInfo.InvariantCulture);
        SelectedType = p?.Type ?? PackageType.Standard;
        SelectedRoute = RouteOptions.FirstOrDefault(r => r.Id == p?.RouteId) ?? RouteOptions.FirstOrDefault();
        DeadlineText = p?.ExpressDeadline is { } d ? TimeFormat.Format(d) : "";
        HandlingNotes = p?.HandlingNotes ?? "";
        Notes = p?.Notes ?? "";
        ClearFieldErrors();
        OnPropertyChanged(string.Empty);
    }

    protected override Result TrySave()
    {
        ClearFieldErrors();
        var problems = new List<string>();

        var id = Id.Trim();
        if (IsAdd && Session.Session.Packages.Any(p => p.Id == id)) IdError = "This ID already exists.";
        else if (IsAdd && !System.Text.RegularExpressions.Regex.IsMatch(id, @"^PKG-\d{4}$")) IdError = "Use the format PKG-1234.";
        if (string.IsNullOrWhiteSpace(Destination)) DestinationError = "Destination is required.";
        var weight = ParsePositive(WeightText, out var weightError); WeightError = weightError;
        var volume = ParsePositive(VolumeText, out var volumeError); VolumeError = volumeError;
        if (!int.TryParse(DepthText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var depth) || depth <= 0)
            DepthError = "Enter whole minutes greater than zero.";
        if (SelectedRoute is null) RouteError = "Choose a route.";

        TimeSpan? deadline = null;
        if (IsExpress)
        {
            if (string.IsNullOrWhiteSpace(DeadlineText)) DeadlineError = "Express packages need a deadline.";
            else if (!TimeFormat.TryParse(DeadlineText, out var parsed)) DeadlineError = "Use a time like 10:30 AM.";
            else deadline = parsed;
        }

        if (HasFieldErrors()) return Result.Failure("Fix the highlighted fields.");

        var package = new Package
        {
            Id = IsAdd ? id : _original!.Id,
            Destination = Destination.Trim(),
            WeightLb = weight,
            VolumeCuFt = volume,
            Type = SelectedType,
            RouteId = SelectedRoute!.Id,
            DepthMinutes = depth,
            ExpressDeadline = deadline,
            HandlingNotes = HandlingNotes.Trim(),
            Notes = Notes.Trim()
        };

        var result = IsAdd ? Session.AddPackage(package) : Session.UpdatePackage(package);
        if (!result.IsSuccess)
        {
            problems.AddRange(result.Errors);
            SetErrors(problems);
            return result;
        }
        _original = package;
        return result;
    }

    protected override Result TryDelete() => Session.RemovePackage(_original!.Id);

    private static double ParsePositive(string text, out string error)
    {
        error = "";
        if (double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var value) && value > 0)
            return value;
        error = "Enter a number greater than zero.";
        return 0;
    }

    private void ClearFieldErrors()
    {
        IdError = DestinationError = WeightError = VolumeError = DepthError = RouteError = DeadlineError = "";
    }

    private bool HasFieldErrors() =>
        new[] { IdError, DestinationError, WeightError, VolumeError, DepthError, RouteError, DeadlineError }.Any(e => e.Length > 0);
}
