using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Ai;
using AIDispatchLoadPlanner.Services.Presentation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>
/// Planning Considerations for one shipment. The C# facts are always present; AI text is shown only when it
/// exists, labelled as an AI suggestion, and is never used for any figure.
/// </summary>
public sealed partial class PlanningConsiderationsViewModel : ObservableObject
{
    private readonly DispatchPlanningService _planning;
    private readonly string? _vehicleId;
    private CancellationTokenSource? _cts;

    public PlanningConsiderationsViewModel(DispatchSessionService session, DispatchPlanningService planning, string packageId)
    {
        _planning = planning;
        PackageId = packageId;
        var package = session.Session.Packages.First(p => p.Id == packageId);
        var plan = session.Plan!;
        var assignment = plan.Assignments.First(a => a.PackageId == packageId);
        var vehicle = assignment.VehicleId is { } id ? session.Session.Vehicles.FirstOrDefault(v => v.Id == id) : null;
        var vehiclePlan = vehicle is null ? null : plan.VehiclePlans.FirstOrDefault(v => v.VehicleId == vehicle.Id);
        var route = session.Session.Routes.FirstOrDefault(r => r.Id == package.RouteId);
        _vehicleId = vehicle?.Id;

        Heading = $"{package.Id} \u00B7 {package.Destination}";
        RouteFact = vehicle is null
            ? $"Route {DisplayText.Route(route, package.RouteId)}. Not on a vehicle yet."
            : vehicle.ServiceRouteIds.Contains(package.RouteId)
                ? $"Route {DisplayText.Route(route, package.RouteId)} is served by {vehicle.Id}."
                : $"Route {DisplayText.Route(route, package.RouteId)} is NOT served by {vehicle.Id}.";
        CapacityFact = vehiclePlan is null
            ? "Capacity: not counted while the shipment is off a vehicle."
            : $"Capacity: {vehicle!.Id} is at {Math.Round(vehiclePlan.UtilizationPercent):0}% ({StatePresentation.ForCapacity(vehiclePlan.CapacityState).Text}).";
        TimingFact = assignment.Eta is { } eta
            ? $"Timing: ETA {TimeFormat.Format(eta)}" + (package.ExpressDeadline is { } d ? $", deadline {TimeFormat.Format(d)}" : "") +
              (assignment.ExpressTiming is ExpressTiming.NotApplicable ? "." : $" ({TimingWord(assignment.ExpressTiming)}).")
            : "Timing: no ETA while the shipment is off a vehicle.";
        CapabilityFact = package.RequiredCapability is { } cap
            ? (vehicle is null ? $"Needs {DisplayText.Capability(cap)}."
                : vehicle.Capabilities.Contains(cap) ? $"Needs {DisplayText.Capability(cap)}; {vehicle.Id} supports it."
                : $"Needs {DisplayText.Capability(cap)}; {vehicle.Id} does NOT support it.")
            : "No special capability needed.";

        var options = session.GetReassignOptions(packageId);
        AlternativesFact = options.Count == 0
            ? "No other eligible vehicle."
            : "Other eligible vehicles: " + string.Join("; ", options.Select(o =>
                $"{o.Vehicle.Id} ({Math.Round(o.UtilizationAfterPercent):0}% after move)"));
        AiText = assignment.ConsiderationText ?? "";
    }

    private static string TimingWord(ExpressTiming t) => t switch
    {
        ExpressTiming.OnTime => "on time",
        ExpressTiming.AtRisk => "deadline at risk",
        ExpressTiming.Late => "late",
        _ => ""
    };

    public string PackageId { get; }
    public string Heading { get; }
    public string RouteFact { get; }
    public string CapacityFact { get; }
    public string TimingFact { get; }
    public string CapabilityFact { get; }
    public string AlternativesFact { get; }
    public string AiText { get; }
    public bool HasAiText => AiText.Length > 0;
    public IReadOnlyList<string> Facts => new[] { RouteFact, CapacityFact, TimingFact, CapabilityFact, AlternativesFact };

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasExplanation))] private string _explanation = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanExplain))] private bool _isExplaining;

    public bool HasExplanation => Explanation.Length > 0;
    public bool HasError => ErrorMessage.Length > 0;
    public bool CanExplain => !IsExplaining;

    /// <summary>Asks AI to explain the C# facts. On any failure nothing is shown except the reason.</summary>
    [RelayCommand(CanExecute = nameof(CanExplain))]
    private async Task ExplainAsync()
    {
        IsExplaining = true;
        ErrorMessage = "";
        _cts = new CancellationTokenSource();
        try
        {
            var result = await _planning.ExplainAsync(new ConsiderationFacts(PackageId, _vehicleId ?? "", Facts), _cts.Token);
            if (result.IsSuccess) Explanation = result.Value ?? "";
            else if (result.Failure!.Kind != AiFailureKind.Cancelled)
                ErrorMessage = AiFailureText.Describe(result.Failure, "Your plan is unchanged.").Title;
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            IsExplaining = false;
        }
    }

    partial void OnIsExplainingChanged(bool value) => ExplainCommand.NotifyCanExecuteChanged();
}
