using AIProcessDiagramDrafting.Models;

namespace AIProcessDiagramDrafting.Services;

public interface IWorkflowExtractionService
{
    Task<WorkflowResponse> GetResultsFromAI(string processDescription, CancellationToken cancellationToken = default);
}
