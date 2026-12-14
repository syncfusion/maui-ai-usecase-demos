using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services.Presentation;

/// <summary>
/// How a state looks. Every state carries text, an icon and a colour so meaning never depends on colour alone.
/// Colour keys name resources in Resources/Styles/Colors.xaml (light and dark variants live there).
/// </summary>
public sealed record StateVisual(string Text, string Icon, string ColorKey, string BackgroundKey, string AccessibleName);

public static class StatePresentation
{
    private static StateVisual V(string text, string icon, string key, string? name = null) =>
        new(text, icon, key, key + "Container", name ?? text);

    public static StateVisual ForCapacity(CapacityState state) => state switch
    {
        CapacityState.Normal => V("Normal", MaterialGlyphs.CheckCircle, "StateGreen", "Capacity normal"),
        CapacityState.NearCapacity => V("Near Capacity", MaterialGlyphs.Info, "StateAmber", "Capacity near limit"),
        CapacityState.Review => V("Review", MaterialGlyphs.Warning, "StateOrange", "Capacity needs review"),
        CapacityState.Blocked => V("Over Capacity", MaterialGlyphs.Block, "StateRed", "Capacity exceeded"),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    public static StateVisual ForSeverity(AlertSeverity severity) => severity switch
    {
        AlertSeverity.Info => V("Info", MaterialGlyphs.Info, "StateBlue"),
        AlertSeverity.Warning => V("Warning", MaterialGlyphs.Warning, "StateAmber"),
        AlertSeverity.Blocking => V("Blocking", MaterialGlyphs.Error, "StateRed", "Blocking issue"),
        _ => throw new ArgumentOutOfRangeException(nameof(severity))
    };

    public static StateVisual ForPackageType(PackageType type) => type switch
    {
        PackageType.Standard => V("Standard", MaterialGlyphs.Inventory2, "TypeStandard"),
        PackageType.Express => V("Express", MaterialGlyphs.Bolt, "TypeExpress"),
        PackageType.Fragile => V("Fragile", MaterialGlyphs.WineBar, "TypeFragile"),
        PackageType.Heavy => V("Heavy", MaterialGlyphs.FitnessCenter, "TypeHeavy"),
        PackageType.Refrigerated => V("Refrigerated", MaterialGlyphs.AcUnit, "TypeRefrigerated"),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public static StateVisual ForPlanState(PlanState state) => state switch
    {
        PlanState.SuggestedPlanReady => V("Suggested Plan Ready", MaterialGlyphs.AutoAwesome, "StateBlue"),
        PlanState.DispatcherModified => V("Dispatcher Modified", MaterialGlyphs.Edit, "StateAmber"),
        PlanState.ReadyForApproval => V("Ready for Approval", MaterialGlyphs.TaskAlt, "StateGreen"),
        PlanState.Approved => V("Approved", MaterialGlyphs.Verified, "StateGreen"),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    public static StateVisual ForExpressTiming(ExpressTiming timing) => timing switch
    {
        ExpressTiming.NotApplicable => V("", "", "StateBlue", "No deadline"),
        ExpressTiming.OnTime => V("On time", MaterialGlyphs.CheckCircle, "StateGreen"),
        ExpressTiming.AtRisk => V("At risk", MaterialGlyphs.Warning, "StateAmber"),
        ExpressTiming.Late => V("Late", MaterialGlyphs.Block, "StateRed"),
        _ => throw new ArgumentOutOfRangeException(nameof(timing))
    };

    /// <summary>Label for AI-originated text. Computed values never carry this.</summary>
    public static StateVisual AiSuggestion { get; } = V("AI suggestion", MaterialGlyphs.AutoAwesome, "StateBlue");

    /// <summary>Resource key of a vehicle's fixed colour, e.g. "VehicleBlue". Unknown tokens fall back to neutral.</summary>
    public static string VehicleColorKey(string? colorToken) =>
        colorToken is "Blue" or "Teal" or "Orange" or "Purple" ? "Vehicle" + colorToken : "VehicleNeutral";
}
