namespace AIDispatchLoadPlanner.Models;

public sealed record SeedData(
    IReadOnlyList<DeliveryRoute> Routes,
    IReadOnlyList<Vehicle> Vehicles,
    IReadOnlyList<Package> Packages,
    TimingConstants Timing);
