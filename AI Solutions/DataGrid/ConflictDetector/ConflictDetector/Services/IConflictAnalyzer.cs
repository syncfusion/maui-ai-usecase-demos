using ConflictDetector.Models;

namespace ConflictDetector.Services;

public interface IConflictAnalyzer
{
    Task<IReadOnlyList<ConflictResult>> AnalyzeAsync(
        IReadOnlyList<Requirement> requirements,
        CancellationToken cancellationToken = default);
}
