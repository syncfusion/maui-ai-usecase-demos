namespace AIDispatchLoadPlanner.Models;

/// <summary>In-memory state of one planning session. Cleared by <c>DispatchSessionService.Reset()</c>.</summary>
public sealed class DispatchSession
{
    public List<Package> Packages { get; set; } = new();
    public List<Vehicle> Vehicles { get; set; } = new();
    public List<DeliveryRoute> Routes { get; set; } = new();
    public TimingConstants Timing { get; set; } = new();
    public DispatchPlan? Plan { get; set; }
    /// <summary>Dispatcher changes that regeneration must never overwrite, keyed by package id.</summary>
    public Dictionary<string, ShipmentAssignment> Pinned { get; } = new();
    public string RouteFilter { get; set; } = "";
    public string SearchText { get; set; } = "";
    public string? LastAiError { get; set; }
}
