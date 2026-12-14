using System.Collections.ObjectModel;
using System.Globalization;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

public sealed partial class RouteChoice : ObservableObject
{
    public RouteChoice(DeliveryRoute route, bool isSelected) { Route = route; _isSelected = isSelected; }
    public DeliveryRoute Route { get; }
    public string Label => DisplayText.Route(Route, Route.Id);
    [ObservableProperty] private bool _isSelected;
}

public sealed partial class CapabilityChoice : ObservableObject
{
    public CapabilityChoice(VehicleCapability capability, bool isSelected) { Capability = capability; _isSelected = isSelected; }
    public VehicleCapability Capability { get; }
    public string Label => DisplayText.Capability(Capability);
    [ObservableProperty] private bool _isSelected;
}

/// <summary>Vehicle Details (view, inline edit, inline delete confirmation) and Add Vehicle.</summary>
public sealed partial class VehicleEditorViewModel : EditorViewModelBase
{
    private Vehicle? _original;

    public VehicleEditorViewModel(DispatchSessionService session, ModalService modal, Vehicle? vehicle)
        : base(session, modal, vehicle is null ? EditorMode.Add : EditorMode.View)
    {
        _original = vehicle;
        StatusOptions = Enum.GetValues<VehicleStatus>();
        LoadFields();
    }

    public IReadOnlyList<VehicleStatus> StatusOptions { get; }
    public ObservableCollection<RouteChoice> RouteChoices { get; } = new();
    public ObservableCollection<CapabilityChoice> CapabilityChoices { get; } = new();

    public override string Title => IsAdd ? "Add vehicle" : IsEditing ? $"Edit {_original!.Id}" : $"{_original!.Id} \u00B7 {_original.Name}";
    public override string DeleteQuestion =>
        $"Delete {_original?.Id}? Packages are re-checked for an eligible vehicle afterwards.";

    [ObservableProperty] private string _id = "";
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _departureText = "";
    [ObservableProperty] private string _maxWeightText = "";
    [ObservableProperty] private string _maxVolumeText = "";
    [ObservableProperty] private VehicleStatus _selectedStatus;
    [ObservableProperty] private string _notes = "";

    [ObservableProperty] private string _idError = "";
    [ObservableProperty] private string _nameError = "";
    [ObservableProperty] private string _routesError = "";
    [ObservableProperty] private string _departureError = "";
    [ObservableProperty] private string _maxWeightError = "";
    [ObservableProperty] private string _maxVolumeError = "";

    // Read-only display of the saved vehicle.
    public Vehicle? Original => _original;
    public string ColorToken => _original?.Color ?? Session.NextVehicleColor();
    public string NameDisplay => _original?.Name ?? "";
    public string RoutesDisplay => _original is null ? ""
        : string.Join(", ", _original.ServiceRouteIds.Select(id => DisplayText.Route(Session.Session.Routes.FirstOrDefault(r => r.Id == id), id)));
    public string DepartureDisplay => _original is null ? "" : TimeFormat.Format(_original.DepartureTime);
    public string CapacityDisplay => _original is null ? "" : DisplayText.Capacity(_original.MaxWeightLb, _original.MaxVolumeCuFt);
    public string CapabilitiesDisplay => _original is null || _original.Capabilities.Count == 0
        ? "No special capabilities" : string.Join(", ", _original.Capabilities.Select(DisplayText.Capability));
    public string StatusDisplay => _original is null ? "" : DisplayText.Status(_original.Status);
    public string NotesDisplay => string.IsNullOrWhiteSpace(_original?.Notes) ? "None" : _original!.Notes;

    protected override void LoadFields()
    {
        var v = _original;
        Id = v?.Id ?? Session.NextVehicleId();
        Name = v?.Name ?? "";
        DepartureText = v is null ? "8:00 AM" : TimeFormat.Format(v.DepartureTime);
        MaxWeightText = v is null ? "" : v.MaxWeightLb.ToString("0.##", CultureInfo.InvariantCulture);
        MaxVolumeText = v is null ? "" : v.MaxVolumeCuFt.ToString("0.##", CultureInfo.InvariantCulture);
        SelectedStatus = v?.Status ?? VehicleStatus.Available;
        Notes = v?.Notes ?? "";

        RouteChoices.Clear();
        foreach (var route in Session.Session.Routes)
            RouteChoices.Add(new RouteChoice(route, v?.ServiceRouteIds.Contains(route.Id) == true));
        CapabilityChoices.Clear();
        foreach (var capability in Enum.GetValues<VehicleCapability>())
            CapabilityChoices.Add(new CapabilityChoice(capability, v?.Capabilities.Contains(capability) == true));

        IdError = NameError = RoutesError = DepartureError = MaxWeightError = MaxVolumeError = "";
        OnPropertyChanged(string.Empty);
    }

    protected override Result TrySave()
    {
        IdError = NameError = RoutesError = DepartureError = MaxWeightError = MaxVolumeError = "";
        var id = Id.Trim();

        if (IsAdd && Session.Session.Vehicles.Any(v => v.Id == id)) IdError = "This ID already exists.";
        else if (IsAdd && !System.Text.RegularExpressions.Regex.IsMatch(id, @"^VH-\d{2}$")) IdError = "Use the format VH-01.";
        if (string.IsNullOrWhiteSpace(Name)) NameError = "Vehicle name is required.";
        var routes = RouteChoices.Where(r => r.IsSelected).Select(r => r.Route.Id).ToList();
        if (routes.Count == 0) RoutesError = "Choose at least one route.";
        if (!TimeFormat.TryParse(DepartureText, out var departure)) DepartureError = "Use a time like 8:00 AM.";
        var maxWeight = ParsePositive(MaxWeightText, out var weightError); MaxWeightError = weightError;
        var maxVolume = ParsePositive(MaxVolumeText, out var volumeError); MaxVolumeError = volumeError;

        if (new[] { IdError, NameError, RoutesError, DepartureError, MaxWeightError, MaxVolumeError }.Any(e => e.Length > 0))
            return Result.Failure("Fix the highlighted fields.");

        var vehicle = new Vehicle
        {
            Id = IsAdd ? id : _original!.Id,
            Name = Name.Trim(),
            Color = _original?.Color ?? Session.NextVehicleColor(),
            ServiceRouteIds = routes,
            DepartureTime = departure,
            MaxWeightLb = maxWeight,
            MaxVolumeCuFt = maxVolume,
            Capabilities = CapabilityChoices.Where(c => c.IsSelected).Select(c => c.Capability).ToList(),
            Status = SelectedStatus,
            Notes = Notes.Trim()
        };

        var result = IsAdd ? Session.AddVehicle(vehicle) : Session.UpdateVehicle(vehicle);
        if (!result.IsSuccess) { SetErrors(result.Errors); return result; }
        _original = vehicle;
        return result;
    }

    protected override Result TryDelete() => Session.RemoveVehicle(_original!.Id);

    private static double ParsePositive(string text, out string error)
    {
        error = "";
        if (double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var value) && value > 0)
            return value;
        error = "Enter a number greater than zero.";
        return 0;
    }
}
