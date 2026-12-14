namespace AIDispatchLoadPlanner.Models;

/// <summary>The three workflow pages. The numeric value is the step number shown in the header.</summary>
public enum AppStep
{
    PackageIntake = 1,
    DispatchPlanReview = 2,
    ApprovedDispatchPlan = 3
}
