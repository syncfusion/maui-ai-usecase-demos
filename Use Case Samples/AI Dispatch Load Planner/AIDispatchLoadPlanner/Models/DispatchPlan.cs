namespace AIDispatchLoadPlanner.Models;

/// <summary>An immutable snapshot of a plan. Recalculation returns a new snapshot.</summary>
public sealed record DispatchPlan
{
    public PlanState PlanState { get; init; } = PlanState.SuggestedPlanReady;
    public IReadOnlyList<VehicleLoadPlan> VehiclePlans { get; init; } = Array.Empty<VehicleLoadPlan>();
    /// <summary>Every package exactly once: assigned, future-dispatch or unassigned.</summary>
    public IReadOnlyList<ShipmentAssignment> Assignments { get; init; } = Array.Empty<ShipmentAssignment>();
    public IReadOnlyList<OperationalAlert> Alerts { get; init; } = Array.Empty<OperationalAlert>();
    public DateTimeOffset GeneratedAt { get; init; }
    public DateTimeOffset? ApprovedAt { get; init; }
    public Guid? ApprovalId { get; init; }
    public bool IsReadOnly => PlanState == PlanState.Approved;

    public IEnumerable<ShipmentAssignment> FutureDispatch => Assignments.Where(a => a.Status == AssignmentStatus.FutureDispatch);
    public IEnumerable<ShipmentAssignment> Unassigned => Assignments.Where(a => a.Status == AssignmentStatus.Unassigned);
    public int BlockingCount => Alerts.Count(a => a.IsBlocking);
    public int WarningCount => Alerts.Count(a => a.Severity == AlertSeverity.Warning);
}
