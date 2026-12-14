namespace AIDispatchLoadPlanner.Models;

public sealed record ShipmentAssignment
{
    public required string PackageId { get; init; }
    public string? VehicleId { get; init; }
    /// <summary>1-based within the vehicle; 0 when not assigned to a vehicle.</summary>
    public int StopSequence { get; init; }
    public AssignmentStatus Status { get; init; } = AssignmentStatus.Assigned;
    public AssignmentOrigin Origin { get; init; } = AssignmentOrigin.AiSuggested;
    public string? FutureDispatchReason { get; init; }
    /// <summary>AI explanation. Display only; never used for calculations.</summary>
    public string? ConsiderationText { get; init; }
    public TimeSpan? Eta { get; init; }
    public ExpressTiming ExpressTiming { get; init; } = ExpressTiming.NotApplicable;
    public IReadOnlyList<string> AlertIds { get; init; } = Array.Empty<string>();

    public bool IsPinned => Origin == AssignmentOrigin.DispatcherModified;
}
