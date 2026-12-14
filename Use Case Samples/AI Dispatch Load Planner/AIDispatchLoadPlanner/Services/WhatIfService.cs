using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Services;

/// <summary>What a reassignment would do to the target vehicle. All figures are computed by C#.</summary>
public sealed record ReassignOption(
    Vehicle Vehicle,
    double UtilizationAfterPercent,
    CapacityState CapacityAfter,
    TimeSpan? EtaAfter,
    int? EtaChangeMinutes,
    bool DepartureReadyAfter,
    int BlockingAlertsAfter,
    string RouteText,
    string CapabilityText)
{
    public bool WouldCreateBlockingIssue => BlockingAlertsAfter > 0;
}

public sealed record PlanChange(string PackageId, string? FromVehicleId, int FromStop, string? ToVehicleId, int ToStop, string Description);

/// <summary>A candidate plan that has not been applied. Only the dispatcher can apply it.</summary>
public sealed record PlanPreview(DispatchPlan ResultingPlan, IReadOnlyList<PlanChange> Changes)
{
    public bool IsIdentical => Changes.Count == 0;
    public int BlockingAfter => ResultingPlan.BlockingCount;
}

/// <summary>Read-only simulations over a plan: reassignment options and alternative-plan previews.</summary>
public sealed class WhatIfService
{
    private readonly EligibilityValidationService _eligibility;
    private readonly PlanValidationService _validation;

    public WhatIfService(EligibilityValidationService eligibility, PlanValidationService validation)
    {
        _eligibility = eligibility;
        _validation = validation;
    }

    /// <summary>
    /// Eligible alternatives only, current vehicle excluded. Ineligible vehicles are never listed, so the
    /// dispatcher cannot pick one.
    /// </summary>
    public IReadOnlyList<ReassignOption> GetReassignOptions(DispatchSession session, DispatchPlan plan, string packageId)
    {
        var package = session.Packages.FirstOrDefault(p => p.Id == packageId);
        var current = plan.Assignments.FirstOrDefault(a => a.PackageId == packageId);
        if (package is null || current is null) return Array.Empty<ReassignOption>();

        var options = new List<ReassignOption>();
        foreach (var vehicle in _eligibility.GetEligibleVehicles(package, session.Vehicles))
        {
            if (current.Status == AssignmentStatus.Assigned && current.VehicleId == vehicle.Id) continue;

            var next = plan.Assignments.Where(a => a.VehicleId == vehicle.Id).Select(a => a.StopSequence).DefaultIfEmpty(0).Max() + 1;
            var moved = current with
            {
                VehicleId = vehicle.Id, StopSequence = next, Status = AssignmentStatus.Assigned,
                Origin = AssignmentOrigin.DispatcherModified, FutureDispatchReason = null
            };
            var assignments = plan.Assignments.Select(a => a.PackageId == packageId ? moved : a).ToList();
            var simulated = _validation.Recalculate(plan with { Assignments = assignments },
                session.Packages, session.Vehicles, session.Timing,
                new[] { vehicle.Id, current.VehicleId ?? vehicle.Id });

            var target = simulated.VehiclePlans.First(v => v.VehicleId == vehicle.Id);
            var after = simulated.Assignments.First(a => a.PackageId == packageId);
            var change = current.Eta is { } before && after.Eta is { } later ? (int?)Math.Round((later - before).TotalMinutes) : null;

            options.Add(new ReassignOption(
                vehicle, target.UtilizationPercent, target.CapacityState, after.Eta, change, target.DepartureReady,
                target.Alerts.Count(a => a.IsBlocking),
                $"Serves {string.Join(", ", vehicle.ServiceRouteIds)}",
                package.RequiredCapability is { } cap ? $"Supports {DisplayText.Capability(cap)}" : "No special capability needed"));
        }
        return options;
    }

    /// <summary>
    /// Builds the plan a suggestion would produce (pinned dispatcher changes always win) and lists what would
    /// change, without touching the current plan.
    /// </summary>
    public PlanPreview Preview(DispatchSession session, DispatchPlan current, IEnumerable<ShipmentAssignment> suggested, DateTimeOffset now)
    {
        var merged = suggested
            .Where(a => !session.Pinned.ContainsKey(a.PackageId))
            .Select(a => a with { Origin = AssignmentOrigin.AiSuggested })
            .Concat(session.Pinned.Values)
            .ToList();
        var resulting = _validation.BuildPlan(session.Packages, session.Vehicles, merged, session.Timing, now);
        return new PlanPreview(resulting, Diff(current, resulting));
    }

    public static IReadOnlyList<PlanChange> Diff(DispatchPlan from, DispatchPlan to)
    {
        var before = from.Assignments.ToDictionary(a => a.PackageId);
        var changes = new List<PlanChange>();
        foreach (var after in to.Assignments.OrderBy(a => a.PackageId, StringComparer.Ordinal))
        {
            if (!before.TryGetValue(after.PackageId, out var old)) continue;
            var sameVehicle = old.VehicleId == after.VehicleId && old.Status == after.Status;
            if (sameVehicle && old.StopSequence == after.StopSequence) continue;

            var description = !sameVehicle
                ? $"{after.PackageId} moves from {Where(old)} to {Where(after)}."
                : $"{after.PackageId} changes from stop {old.StopSequence} to stop {after.StopSequence} on {after.VehicleId}.";
            changes.Add(new PlanChange(after.PackageId, old.VehicleId, old.StopSequence, after.VehicleId, after.StopSequence, description));
        }
        return changes;
    }

    private static string Where(ShipmentAssignment a) => a.Status switch
    {
        AssignmentStatus.Assigned => $"{a.VehicleId} stop {a.StopSequence}",
        AssignmentStatus.FutureDispatch => "future dispatch",
        _ => "unassigned"
    };
}
