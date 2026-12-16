using ConflictDetector.Models;

namespace ConflictDetector.Services;

public sealed class InMemoryRequirementRepository : IRequirementRepository
{
    private List<Requirement> _requirements = new();
    private List<ConflictResult> _conflicts = new();

    public void ReplaceAll(IReadOnlyList<Requirement> requirements)
    {
        _requirements = requirements.ToList();
        _conflicts = new List<ConflictResult>();
    }

    public IReadOnlyList<Requirement> GetAll() => _requirements;

    public Requirement? GetById(string id) =>
        _requirements.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));

    public int Count() => _requirements.Count;

    public void ReplaceConflicts(IReadOnlyList<ConflictResult> conflicts) =>
        _conflicts = conflicts.ToList();

    public IReadOnlyList<ConflictResult> GetConflicts() => _conflicts;

    public void ClearConflicts() => _conflicts = new List<ConflictResult>();
}
