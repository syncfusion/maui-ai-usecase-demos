using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

/// <summary>
/// In-memory workflow state for one planning session. Applies dispatcher changes (reassign, reorder,
/// defer), protects them from regeneration, gates approval and resets to the seed data.
/// </summary>
public sealed class DispatchSessionService
{
    private readonly PlanValidationService _validation;
    private readonly EligibilityValidationService _eligibility;
    private readonly TimeProvider _time;
    private readonly IDispatchDataService _data;
    private readonly WhatIfService _whatIf;
    private readonly Dictionary<string, (string VehicleId, int Stop)> _deferredFrom = new();
    private SeedData? _seed;

    public DispatchSessionService(
        PlanValidationService validation, EligibilityValidationService eligibility,
        TimeProvider? time = null, IDispatchDataService? data = null)
    {
        _validation = validation;
        _eligibility = eligibility;
        _time = time ?? TimeProvider.System;
        _data = data ?? new DispatchDataService();
        _whatIf = new WhatIfService(eligibility, validation);
    }

    public DispatchSession Session { get; private set; } = new();
    public DispatchPlan? Plan => Session.Plan;
    public event EventHandler? Changed;

    /// <summary>Raised by <see cref="Reset"/>, so screens can drop their own filters and transient state.</summary>
    public event EventHandler? SessionReset;

    public void Initialize(SeedData seed)
    {
        _seed = seed;
        Session = CreateSession(seed);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public const string InputsLockedMessage = "A plan already exists. Use Create New Plan to change packages or vehicles.";

    /// <summary>Packages and vehicles can only be edited before a plan exists; the plan is session-owned.</summary>
    public bool InputsLocked => Plan is not null;

    /// <summary>Discards the plan, pinned changes, filters and any edits, restoring the seed data.</summary>
    public void Reset()
    {
        _deferredFrom.Clear();
        Session = _seed is null ? new DispatchSession() : CreateSession(_seed);
        SessionReset?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Builds a plan from validated AI suggestions. Pinned dispatcher changes always win over the suggestion.
    /// </summary>
    public Result<DispatchPlan> ApplySuggestion(IEnumerable<ShipmentAssignment> suggested)
    {
        if (Plan?.IsReadOnly == true) return Result<DispatchPlan>.Failure("The approved plan is read-only.");

        var merged = suggested
            .Where(a => !Session.Pinned.ContainsKey(a.PackageId))
            .Select(a => a with { Origin = AssignmentOrigin.AiSuggested })
            .Concat(Session.Pinned.Values)
            .ToList();

        var plan = _validation.BuildPlan(Session.Packages, Session.Vehicles, merged, Session.Timing, _time.GetUtcNow());
        Session.Plan = plan;
        Session.LastAiError = null;
        SyncPinned();
        Changed?.Invoke(this, EventArgs.Empty);
        return Result<DispatchPlan>.Success(Session.Plan);
    }

    public Result Reassign(string packageId, string vehicleId)
    {
        var guard = Guard(packageId, out var package);
        if (!guard.IsSuccess) return guard;
        var vehicle = Session.Vehicles.FirstOrDefault(v => v.Id == vehicleId);
        if (vehicle is null) return Result.Failure($"Vehicle {vehicleId} does not exist.");

        var check = _eligibility.Check(package!, vehicle);
        if (!check.IsEligible) return Result.Failure(check.Messages);

        var current = Plan!.Assignments.First(a => a.PackageId == packageId);
        if (current.Status == AssignmentStatus.Assigned && current.VehicleId == vehicleId) return Result.Success();

        var nextSequence = Plan.Assignments.Where(a => a.VehicleId == vehicleId).Select(a => a.StopSequence).DefaultIfEmpty(0).Max() + 1;
        var changed = current with
        {
            VehicleId = vehicleId,
            StopSequence = nextSequence,
            Status = AssignmentStatus.Assigned,
            Origin = AssignmentOrigin.DispatcherModified,
            FutureDispatchReason = null
        };
        return Commit(packageId, changed, new[] { vehicleId, current.VehicleId });
    }

    /// <summary>Moves a stop to a 1-based position within its vehicle's route.</summary>
    public Result MoveStop(string packageId, int newSequence)
    {
        var guard = Guard(packageId, out _);
        if (!guard.IsSuccess) return guard;

        var current = Plan!.Assignments.First(a => a.PackageId == packageId);
        if (current.Status != AssignmentStatus.Assigned || current.VehicleId is null)
            return Result.Failure($"{packageId} is not on a vehicle route.");

        var route = Plan.Assignments.Where(a => a.VehicleId == current.VehicleId).OrderBy(a => a.StopSequence).ToList();
        if (newSequence < 1 || newSequence > route.Count)
            return Result.Failure($"Stop position must be between 1 and {route.Count}.");

        route.RemoveAll(a => a.PackageId == packageId);
        route.Insert(newSequence - 1, current);

        var changedAssignments = route
            .Select((a, i) => a with { StopSequence = i + 1, Origin = AssignmentOrigin.DispatcherModified })
            .ToList();
        var others = Plan.Assignments.Where(a => a.VehicleId != current.VehicleId).Concat(changedAssignments);
        return Apply(others, new[] { current.VehicleId });
    }

    public Result Defer(string packageId, string? reason)
    {
        var guard = Guard(packageId, out _);
        if (!guard.IsSuccess) return guard;
        if (string.IsNullOrWhiteSpace(reason)) return Result.Failure("A reason is required to schedule a shipment for future dispatch.");

        var current = Plan!.Assignments.First(a => a.PackageId == packageId);
        if (current.Status == AssignmentStatus.Assigned && current.VehicleId is not null)
            _deferredFrom[packageId] = (current.VehicleId, current.StopSequence);
        var changed = current with
        {
            VehicleId = null,
            StopSequence = 0,
            Status = AssignmentStatus.FutureDispatch,
            Origin = AssignmentOrigin.DispatcherModified,
            FutureDispatchReason = reason.Trim()
        };
        return Commit(packageId, changed, new[] { current.VehicleId });
    }

    /// <summary>Sets the full stop order of one vehicle in a single recalculation (used when Reorder Stops is finished).</summary>
    public Result Reorder(string vehicleId, IReadOnlyList<string> orderedPackageIds)
    {
        if (Plan is null) return Result.Failure("There is no plan yet.");
        if (Plan.IsReadOnly) return Result.Failure("The approved plan is read-only.");
        var route = Plan.Assignments.Where(a => a.Status == AssignmentStatus.Assigned && a.VehicleId == vehicleId).ToList();
        if (orderedPackageIds.Count != route.Count || orderedPackageIds.Distinct().Count() != route.Count ||
            !route.All(a => orderedPackageIds.Contains(a.PackageId)))
            return Result.Failure($"The new order must list exactly the {route.Count} shipments on {vehicleId}.");

        var byId = route.ToDictionary(a => a.PackageId);
        var reordered = orderedPackageIds
            .Select((id, i) => byId[id] with { StopSequence = i + 1, Origin = AssignmentOrigin.DispatcherModified })
            .ToList();
        var unchanged = route.OrderBy(a => a.StopSequence).Select(a => a.PackageId).SequenceEqual(orderedPackageIds);
        if (unchanged) return Result.Success();
        return Apply(Plan.Assignments.Where(a => a.VehicleId != vehicleId).Concat(reordered), new[] { vehicleId });
    }

    /// <summary>Takes a shipment out of future dispatch: back on its previous vehicle if still eligible, otherwise unassigned.</summary>
    public Result UndoDefer(string packageId)
    {
        var guard = Guard(packageId, out var package);
        if (!guard.IsSuccess) return guard;
        var current = Plan!.Assignments.First(a => a.PackageId == packageId);
        if (current.Status != AssignmentStatus.FutureDispatch) return Result.Failure($"{packageId} is not scheduled for future dispatch.");

        if (_deferredFrom.TryGetValue(packageId, out var from))
        {
            var vehicle = Session.Vehicles.FirstOrDefault(v => v.Id == from.VehicleId);
            if (vehicle is not null && _eligibility.IsEligible(package!, vehicle)) return Reassign(packageId, vehicle.Id);
        }
        var changed = current with { VehicleId = null, StopSequence = 0, Status = AssignmentStatus.Unassigned,
            Origin = AssignmentOrigin.DispatcherModified, FutureDispatchReason = null };
        return Commit(packageId, changed, Array.Empty<string?>());
    }

    public IReadOnlyList<ReassignOption> GetReassignOptions(string packageId) =>
        Plan is null ? Array.Empty<ReassignOption>() : _whatIf.GetReassignOptions(Session, Plan, packageId);

    /// <summary>Shows what a validated suggestion would do. Nothing changes until <see cref="ApplySuggestion"/>.</summary>
    public Result<PlanPreview> PreviewSuggestion(IEnumerable<ShipmentAssignment> suggested)
    {
        if (Plan is null) return Result<PlanPreview>.Failure("There is no plan yet.");
        if (Plan.IsReadOnly) return Result<PlanPreview>.Failure("The approved plan is read-only.");
        return Result<PlanPreview>.Success(_whatIf.Preview(Session, Plan, suggested, _time.GetUtcNow()));
    }

    /// <summary>
    /// Approves the plan after final validation. A repeat call with the same id is a no-op success;
    /// a different id on an approved plan is rejected.
    /// </summary>
    public Result Approve(Guid approvalId)
    {
        if (Plan is null) return Result.Failure("There is no plan to approve.");
        if (Plan.PlanState == PlanState.Approved)
            return Plan.ApprovalId == approvalId ? Result.Success() : Result.Failure("This plan is already approved.");

        var validation = _validation.ValidateForApproval(Plan);
        if (!validation.IsSuccess) return validation;

        Session.Plan = Plan with { PlanState = PlanState.Approved, ApprovalId = approvalId, ApprovedAt = _time.GetUtcNow() };
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    private Result Guard(string packageId, out Package? package)
    {
        package = Session.Packages.FirstOrDefault(p => p.Id == packageId);
        if (Plan is null) return Result.Failure("There is no plan yet.");
        if (Plan.IsReadOnly) return Result.Failure("The approved plan is read-only.");
        if (package is null) return Result.Failure($"Package {packageId} does not exist.");
        return Result.Success();
    }

    private Result Commit(string packageId, ShipmentAssignment changed, IEnumerable<string?> affectedVehicles)
    {
        var assignments = Plan!.Assignments.Select(a => a.PackageId == packageId ? changed : a);
        return Apply(assignments, affectedVehicles);
    }

    private Result Apply(IEnumerable<ShipmentAssignment> assignments, IEnumerable<string?> affectedVehicles)
    {
        var affected = affectedVehicles.Where(v => v is not null).Select(v => v!).ToList();
        var updated = Plan! with { Assignments = assignments.ToList() };
        Session.Plan = _validation.Recalculate(updated, Session.Packages, Session.Vehicles, Session.Timing, affected);
        SyncPinned();
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    private void SyncPinned()
    {
        foreach (var a in Session.Plan!.Assignments.Where(a => a.IsPinned))
            Session.Pinned[a.PackageId] = a;
    }

    // ----- Package and vehicle inputs (Package Intake) -----

    public Result AddPackage(Package package)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        var check = _data.ValidatePackage(package, Session.Packages, Session.Routes, isNew: true);
        if (!check.IsSuccess) return check;
        Session.Packages.Add(package);
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    public Result UpdatePackage(Package package)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        var index = Session.Packages.FindIndex(p => p.Id == package.Id);
        if (index < 0) return Result.Failure($"Package {package.Id} does not exist.");
        var check = _data.ValidatePackage(package, Session.Packages, Session.Routes, isNew: false);
        if (!check.IsSuccess) return check;
        Session.Packages[index] = package;
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    public Result RemovePackage(string packageId)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        if (Session.Packages.RemoveAll(p => p.Id == packageId) == 0) return Result.Failure($"Package {packageId} does not exist.");
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    public Result AddVehicle(Vehicle vehicle)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        var check = _data.ValidateVehicle(vehicle, Session.Vehicles, Session.Routes, isNew: true);
        if (!check.IsSuccess) return check;
        Session.Vehicles.Add(vehicle);
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    public Result UpdateVehicle(Vehicle vehicle)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        var index = Session.Vehicles.FindIndex(v => v.Id == vehicle.Id);
        if (index < 0) return Result.Failure($"Vehicle {vehicle.Id} does not exist.");
        var check = _data.ValidateVehicle(vehicle, Session.Vehicles, Session.Routes, isNew: false);
        if (!check.IsSuccess) return check;
        Session.Vehicles[index] = vehicle;
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    /// <summary>Removes a vehicle. Package eligibility is re-evaluated by whoever reads the session next.</summary>
    public Result RemoveVehicle(string vehicleId)
    {
        if (InputsLocked) return Result.Failure(InputsLockedMessage);
        if (Session.Vehicles.RemoveAll(v => v.Id == vehicleId) == 0) return Result.Failure($"Vehicle {vehicleId} does not exist.");
        Changed?.Invoke(this, EventArgs.Empty);
        return Result.Success();
    }

    /// <summary>The next free id in the PKG-#### format.</summary>
    public string NextPackageId() => "PKG-" + (MaxSuffix(Session.Packages.Select(p => p.Id), "PKG-", 1000) + 1);

    /// <summary>The next free id in the VH-## format.</summary>
    public string NextVehicleId() => "VH-" + (MaxSuffix(Session.Vehicles.Select(v => v.Id), "VH-", 0) + 1).ToString("00");

    /// <summary>The first vehicle colour token not yet used; Neutral once all are taken.</summary>
    public string NextVehicleColor() =>
        VehicleColorTokens.FirstOrDefault(c => Session.Vehicles.All(v => !string.Equals(v.Color, c, StringComparison.OrdinalIgnoreCase)))
        ?? "Neutral";

    public static readonly IReadOnlyList<string> VehicleColorTokens = new[] { "Blue", "Teal", "Orange", "Purple", "Neutral" };

    private static int MaxSuffix(IEnumerable<string> ids, string prefix, int floor) =>
        ids.Select(id => id.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(id[prefix.Length..], out var n) ? n : 0)
           .Append(floor).Max();

    private static DispatchSession CreateSession(SeedData seed) => new()
    {
        Packages = seed.Packages.ToList(),
        Vehicles = seed.Vehicles.ToList(),
        Routes = seed.Routes.ToList(),
        Timing = seed.Timing
    };
}
