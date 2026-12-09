using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services.Ai;

/// <summary>C#-computed facts about one assignment that AI may explain in words. AI adds no numbers.</summary>
public sealed record ConsiderationFacts(string PackageId, string VehicleId, IReadOnlyList<string> Facts);

/// <summary>
/// Asks AI for suggestions and returns them only after C# validation. It never mutates the session or
/// the current plan: applying a result is a separate, dispatcher-driven step.
/// </summary>
public sealed class DispatchPlanningService
{
    private readonly IChatCompletionClient _client;
    private readonly PlanningRequestBuilder _builder;
    private readonly SuggestedPlanValidator _validator;

    public DispatchPlanningService(
        IChatCompletionClient client,
        PlanningRequestBuilder? builder = null,
        SuggestedPlanValidator? validator = null)
    {
        _client = client;
        _builder = builder ?? new PlanningRequestBuilder();
        _validator = validator ?? new SuggestedPlanValidator();
    }

    /// <summary>The request that would be sent. Exposed so the UI and tests can inspect what AI is given.</summary>
    public PlanningRequest BuildRequest(PlanningTask task, DispatchSession session) =>
        _builder.Build(
            task, session.Packages, session.Vehicles, session.Timing, session.Pinned.Values,
            task == PlanningTask.Alternative ? session.Plan?.Assignments : null);

    public async Task<AiResult<SuggestedPlan>> GenerateAsync(PlanningTask task, DispatchSession session, CancellationToken cancellationToken = default)
    {
        var request = BuildRequest(task, session);
        if (request.Packages.Count == 0)
            return AiResult<SuggestedPlan>.Invalid(InvalidReason.MissingPackage, "There are no packages that can be planned.");

        var response = await _client.CompleteJsonAsync(PlanningPrompts.PlanSystem, request.ToJson(), cancellationToken);
        return response.IsSuccess
            ? _validator.Validate(request, response.Value)
            : AiResult<SuggestedPlan>.Fail(response.Failure!);
    }

    public async Task<AiResult<string>> ExplainAsync(ConsiderationFacts facts, CancellationToken cancellationToken = default)
    {
        var user = System.Text.Json.JsonSerializer.Serialize(new
        {
            packageId = facts.PackageId,
            vehicleId = facts.VehicleId,
            facts = facts.Facts.Select(f => TextSanitizer.Clean(f)).ToList()
        }, PlanningRequest.JsonOptions);

        var response = await _client.CompleteJsonAsync(PlanningPrompts.ExplainSystem, user, cancellationToken);
        return response.IsSuccess
            ? _validator.ValidateExplanation(response.Value)
            : AiResult<string>.Fail(response.Failure!);
    }
}
