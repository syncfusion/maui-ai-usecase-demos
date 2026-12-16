using ConflictDetector.Models;

namespace ConflictDetector.Services;

public sealed class ImportResult
{
    public required IReadOnlyList<Requirement> Requirements { get; init; }
    public int SkippedRows { get; init; }
    public int AcceptedRows => Requirements.Count;
}
