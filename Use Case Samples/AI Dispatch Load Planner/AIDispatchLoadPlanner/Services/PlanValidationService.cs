using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

/// <summary>
/// Builds and recalculates dispatch plans: per-vehicle capacity, timing, eligibility and alerts,
/// the plan state machine and the approval gate. Pure and idempotent; it never mutates its inputs.
/// </summary>
public sealed class PlanValidationService
{
    private readonly EligibilityValidationService _eligibility;
    private readonly CapacityCalculationService _capacity;
    private readonly TimingCalculationService _timing;

    public PlanValidationService(
        EligibilityValidationService eligibility,
        CapacityCalculationService capacity,
        TimingCalculationService timing)
    {
        _eligibility = eligibility;
        _capacity = capacity;
        _timing = timing;
    }

    /// <summary>
    /// Builds a plan from assignments. Every package appears exactly once: missing packages become
    /// Unassigned, unknown package ids are dropped, and stop sequences are renumbered 1..n per vehicle.
    /// </summary>
    public DispatchPlan BuildPlan(
        IReadOnlyList<Package> packages, IReadOnlyList<Vehicle> vehicles,
        IEnumerable<ShipmentAssignment> assignments, TimingConstants timing, DateTimeOffset generatedAt)
    {
        var seed = new DispatchPlan { GeneratedAt = generatedAt, Assignments = assignments.ToList() };
        return Compute(seed, packages, vehicles, timing, vehicles.Select(v => v.Id).ToHashSet());
    }

    /// <summary>
    /// Recomputes only the affected vehicles from <paramref name="plan"/>.Assignments; other vehicle
    /// plans are reused. Global alerts and the plan state are always recomputed.
    /// </summary>
    public DispatchPlan Recalculate(
        DispatchPlan plan, IReadOnlyList<Package> packages, IReadOnlyList<Vehicle> vehicles,
        TimingConstants timing, IEnumerable<string> affectedVehicleIds) =>
        Compute(plan, packages, vehicles, timing, affectedVehicleIds.ToHashSet());

    public Result ValidateForApproval(DispatchPlan plan)
    {
        var errors = new List<string>();
        if (plan.PlanState == PlanState.Approved) errors.Add("This plan is already approved.");
        errors.AddRange(plan.Alerts.Where(a => a.IsBlocking).Select(a => a.Message));
        return errors.Count == 0 ? Result.Success() : Result.Failure(errors);
    }

    public bool CanApprove(DispatchPlan plan) => ValidateForApproval(plan).IsSuccess;

    private DispatchPlan Compute(
        DispatchPlan plan, IReadOnlyList<Package> packages, IReadOnlyList<Vehicle> vehicles,
        TimingConstants timing, HashSet<string> affected)
    {
        var packageById = packages.ToDictionary(p => p.Id);
        var vehicleById = vehicles.ToDictionary(v => v.Id);
        var existingPlans = plan.VehiclePlans.ToDictionary(vp => vp.VehicleId);

        // One assignment per known package; anything missing is Unassigned.
        var byPackage = new Dictionary<string, ShipmentAssignment>();
        foreach (var a in plan.Assignments)
            if (packageById.ContainsKey(a.PackageId)) byPackage.TryAdd(a.PackageId, Normalise(a, vehicleById));
        foreach (var p in packages)
            if (!byPackage.ContainsKey(p.Id))
                byPackage[p.Id] = new ShipmentAssignment { PackageId = p.Id, Status = AssignmentStatus.Unassigned };

        var vehiclePlans = new List<VehicleLoadPlan>();
        var finalAssignments = new List<ShipmentAssignment>();
        foreach (var vehicle in vehicles)
        {
            if (!affected.Contains(vehicle.Id) && existingPlans.TryGetValue(vehicle.Id, out var reused))
            {
                vehiclePlans.Add(reused);
                finalAssignments.AddRange(reused.Assignments);
                // Unaffected vehicles keep their stored assignments; drop any incoming duplicates.
                foreach (var a in reused.Assignments) byPackage.Remove(a.PackageId);
                continue;
            }

            var ordered = byPackage.Values
                .Where(a => a.Status == AssignmentStatus.Assigned && a.VehicleId == vehicle.Id)
                .OrderBy(a => a.StopSequence)
                .ThenByDescending(a => a.IsPinned)
                .ThenBy(a => a.PackageId, StringComparer.Ordinal)
                .ToList();
            foreach (var a in ordered) byPackage.Remove(a.PackageId);

            var vp = BuildVehiclePlan(vehicle, ordered, packageById, timing);
            vehiclePlans.Add(vp);
            finalAssignments.AddRange(vp.Assignments);
        }

        // Remaining: future dispatch, unassigned.
        var globalAlerts = new List<OperationalAlert>();
        foreach (var a in byPackage.Values.OrderBy(a => a.PackageId, StringComparer.Ordinal))
        {
            var ids = new List<string>();
            if (a.Status == AssignmentStatus.Unassigned)
            {
                var alert = Alert($"unassigned:{a.PackageId}", AlertKind.Unassigned, AlertSeverity.Blocking, null, a.PackageId,
                    $"{a.PackageId} has no vehicle. Assign it to a vehicle or schedule it for future dispatch.");
                globalAlerts.Add(alert); ids.Add(alert.Id);
            }
            else if (a.Status == AssignmentStatus.FutureDispatch && string.IsNullOrWhiteSpace(a.FutureDispatchReason))
            {
                var alert = Alert($"future-reason:{a.PackageId}", AlertKind.FutureDispatchReason, AlertSeverity.Blocking, null, a.PackageId,
                    $"{a.PackageId} is scheduled for future dispatch without a reason.");
                globalAlerts.Add(alert); ids.Add(alert.Id);
            }
            finalAssignments.Add(a with { AlertIds = ids, Eta = null, ExpressTiming = ExpressTiming.NotApplicable });
        }

        var alerts = vehiclePlans.SelectMany(vp => vp.Alerts).Concat(globalAlerts).ToList();
        var ordered2 = finalAssignments.OrderBy(a => a.PackageId, StringComparer.Ordinal).ToList();

        return plan with
        {
            VehiclePlans = vehiclePlans,
            Assignments = ordered2,
            Alerts = alerts,
            PlanState = DeriveState(plan.PlanState, ordered2, alerts)
        };
    }

    private static ShipmentAssignment Normalise(ShipmentAssignment a, Dictionary<string, Vehicle> vehicles)
    {
        switch (a.Status)
        {
            case AssignmentStatus.Assigned when a.VehicleId is { } id && vehicles.ContainsKey(id):
                return a with { FutureDispatchReason = null };
            case AssignmentStatus.FutureDispatch:
                return a with { VehicleId = null, StopSequence = 0 };
            default:
                return a with { Status = AssignmentStatus.Unassigned, VehicleId = null, StopSequence = 0, FutureDispatchReason = null };
        }
    }

    private VehicleLoadPlan BuildVehiclePlan(
        Vehicle vehicle, List<ShipmentAssignment> ordered, Dictionary<string, Package> packageById, TimingConstants timing)
    {
        var stops = ordered.Select(a => packageById[a.PackageId]).ToList();
        var capacity = _capacity.Calculate(stops, vehicle);
        var times = _timing.Calculate(vehicle, stops, timing);
        var alerts = new List<OperationalAlert>();
        var alertIdsByPackage = new Dictionary<string, List<string>>();

        void Add(OperationalAlert alert)
        {
            alerts.Add(alert);
            if (alert.PackageId is { } pid)
            {
                if (!alertIdsByPackage.TryGetValue(pid, out var list)) alertIdsByPackage[pid] = list = new();
                list.Add(alert.Id);
            }
        }

        var pct = Math.Round(capacity.UtilizationPercent);
        switch (capacity.State)
        {
            case CapacityState.Blocked:
                Add(Alert($"capacity:{vehicle.Id}", AlertKind.Capacity, AlertSeverity.Blocking, vehicle.Id, null,
                    $"{vehicle.Name} is over capacity at {pct:0}%. Move or defer shipments."));
                break;
            case CapacityState.Review:
                Add(Alert($"capacity:{vehicle.Id}", AlertKind.Capacity, AlertSeverity.Warning, vehicle.Id, null,
                    $"{vehicle.Name} is at {pct:0}% of capacity. Review the load."));
                break;
            case CapacityState.NearCapacity:
                Add(Alert($"capacity:{vehicle.Id}", AlertKind.Capacity, AlertSeverity.Info, vehicle.Id, null,
                    $"{vehicle.Name} is near capacity at {pct:0}%."));
                break;
        }

        if (!times.DepartureReady)
            Add(Alert($"departure:{vehicle.Id}", AlertKind.Departure, AlertSeverity.Blocking, vehicle.Id, null,
                $"{vehicle.Name} finishes loading at {TimeFormat.Format(times.LoadingComplete)}, after its {TimeFormat.Format(vehicle.DepartureTime)} departure."));

        if (times.ExceedsShiftEnd && times.RouteEnd is { } end)
            Add(Alert($"shift-end:{vehicle.Id}", AlertKind.Timing, AlertSeverity.Blocking, vehicle.Id, null,
                $"{vehicle.Name} would finish at {TimeFormat.Format(end)}, after the {TimeFormat.Format(timing.ShiftEnd)} shift end."));

        var stopById = times.Stops.ToDictionary(s => s.PackageId);
        foreach (var a in ordered)
        {
            var package = packageById[a.PackageId];
            var check = _eligibility.Check(package, vehicle);
            foreach (var (reason, message) in check.Reasons.Zip(check.Messages))
            {
                var kind = reason switch
                {
                    IneligibilityReason.RouteNotServed => AlertKind.Route,
                    IneligibilityReason.ExceedsVehicleMaximum => AlertKind.Capacity,
                    _ => AlertKind.Handling
                };
                Add(Alert($"eligibility:{a.PackageId}:{reason}", kind, AlertSeverity.Blocking, vehicle.Id, a.PackageId, message));
            }

            var stop = stopById[a.PackageId];
            if (stop.ExpressTiming == ExpressTiming.Late)
                Add(Alert($"express-late:{a.PackageId}", AlertKind.Timing, AlertSeverity.Blocking, vehicle.Id, a.PackageId,
                    $"{a.PackageId} arrives at {TimeFormat.Format(stop.Eta)}, after its {TimeFormat.Format(package.ExpressDeadline!.Value)} deadline."));
            else if (stop.ExpressTiming == ExpressTiming.AtRisk)
                Add(Alert($"express-risk:{a.PackageId}", AlertKind.Timing, AlertSeverity.Warning, vehicle.Id, a.PackageId,
                    $"{a.PackageId} arrives at {TimeFormat.Format(stop.Eta)}, close to its {TimeFormat.Format(package.ExpressDeadline!.Value)} deadline."));
        }

        var finalAssignments = ordered.Select((a, i) =>
        {
            var stop = stopById[a.PackageId];
            return a with
            {
                StopSequence = i + 1,
                Eta = stop.Eta,
                ExpressTiming = stop.ExpressTiming,
                AlertIds = alertIdsByPackage.TryGetValue(a.PackageId, out var ids) ? ids : new List<string>()
            };
        }).ToList();

        return new VehicleLoadPlan
        {
            Vehicle = vehicle,
            Assignments = finalAssignments,
            UsedWeightLb = capacity.UsedWeightLb,
            UsedVolumeCuFt = capacity.UsedVolumeCuFt,
            WeightPercent = capacity.WeightPercent,
            VolumePercent = capacity.VolumePercent,
            UtilizationPercent = capacity.UtilizationPercent,
            CapacityState = capacity.State,
            LoadingCompleteTime = times.LoadingComplete,
            DepartureReady = times.DepartureReady,
            RouteEndTime = times.RouteEnd,
            Alerts = alerts,
            CountsByType = stops.GroupBy(p => p.Type).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    private static PlanState DeriveState(PlanState current, List<ShipmentAssignment> assignments, List<OperationalAlert> alerts)
    {
        if (current == PlanState.Approved) return PlanState.Approved;
        var modified = assignments.Any(a => a.IsPinned);
        if (!modified) return PlanState.SuggestedPlanReady;
        return alerts.Any(a => a.IsBlocking) ? PlanState.DispatcherModified : PlanState.ReadyForApproval;
    }

    private static OperationalAlert Alert(string id, AlertKind kind, AlertSeverity severity, string? vehicleId, string? packageId, string message) =>
        new() { Id = id, Kind = kind, Severity = severity, VehicleId = vehicleId, PackageId = packageId, Message = message };
}
