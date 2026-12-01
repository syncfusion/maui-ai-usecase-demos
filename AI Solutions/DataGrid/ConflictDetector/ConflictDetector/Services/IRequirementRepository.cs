using ConflictDetector.Models;

namespace ConflictDetector.Services;

public interface IRequirementRepository
{
    void ReplaceAll(IReadOnlyList<Requirement> requirements);
    IReadOnlyList<Requirement> GetAll();
    Requirement? GetById(string id);
    int Count();
    void ReplaceConflicts(IReadOnlyList<ConflictResult> conflicts);
    IReadOnlyList<ConflictResult> GetConflicts();
    void ClearConflicts();
}
