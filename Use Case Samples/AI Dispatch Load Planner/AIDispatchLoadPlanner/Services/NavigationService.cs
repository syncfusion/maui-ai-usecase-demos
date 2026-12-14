using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

/// <summary>
/// Gate-aware navigation between the three pages. Steps are not freely navigable:
/// page 2 needs a plan that C# has validated, page 3 needs an approved plan, and an approved
/// plan can only be left through <see cref="StartNewPlan"/>.
/// </summary>
public sealed class NavigationService
{
    private readonly DispatchSessionService _session;

    public NavigationService(DispatchSessionService session)
    {
        _session = session;
        _session.Changed += OnSessionChanged;
    }

    public AppStep CurrentStep { get; private set; } = AppStep.PackageIntake;

    public event EventHandler<AppStep>? StepChanged;

    public bool CanNavigateTo(AppStep step)
    {
        var plan = _session.Plan;
        return step switch
        {
            AppStep.PackageIntake => plan is not { IsReadOnly: true },
            AppStep.DispatchPlanReview => plan is { IsReadOnly: false },
            AppStep.ApprovedDispatchPlan => plan is { PlanState: PlanState.Approved },
            _ => false
        };
    }

    public Result NavigateTo(AppStep step)
    {
        if (!CanNavigateTo(step)) return Result.Failure(Explain(step));
        SetStep(step);
        return Result.Success();
    }

    /// <summary>Create New Plan: resets the session and returns to Package Intake.</summary>
    public void StartNewPlan()
    {
        _session.Reset();
        SetStep(AppStep.PackageIntake);
    }

    private static string Explain(AppStep step) => step switch
    {
        AppStep.DispatchPlanReview => "Generate and validate a dispatch plan first, and note that an approved plan is read-only.",
        AppStep.ApprovedDispatchPlan => "The dispatch plan has not been approved yet.",
        AppStep.PackageIntake => "An approved plan is read-only. Use Create New Plan to start again.",
        _ => "That page is not available."
    };

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        // A reset (no plan) while on a later page always returns to intake.
        if (_session.Plan is null && CurrentStep != AppStep.PackageIntake) SetStep(AppStep.PackageIntake);
    }

    private void SetStep(AppStep step)
    {
        if (step == CurrentStep) return;
        CurrentStep = step;
        StepChanged?.Invoke(this, step);
    }
}
