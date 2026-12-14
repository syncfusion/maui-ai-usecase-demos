namespace AIDispatchLoadPlanner.Models;

public sealed record TimingConstants
{
    public TimeSpan DockStart { get; init; } = new(7, 15, 0);
    public int ServiceMinutes { get; init; } = 8;
    public TimeSpan ShiftEnd { get; init; } = new(17, 0, 0);
    public int ExpressWarningMinutes { get; init; } = 15;
    public IReadOnlyDictionary<PackageType, int> LoadMinutes { get; init; } = new Dictionary<PackageType, int>
    {
        [PackageType.Standard] = 3,
        [PackageType.Express] = 3,
        [PackageType.Fragile] = 6,
        [PackageType.Refrigerated] = 8,
        [PackageType.Heavy] = 15
    };

    public int LoadMinutesFor(PackageType type) => LoadMinutes.TryGetValue(type, out var m) ? m : 0;
}
