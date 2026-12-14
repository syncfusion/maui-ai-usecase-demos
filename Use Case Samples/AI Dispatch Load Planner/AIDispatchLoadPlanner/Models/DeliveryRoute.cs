namespace AIDispatchLoadPlanner.Models;

public sealed record DeliveryRoute
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = "";
    public string Zone { get; init; } = "";
}
