using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

public sealed record StopTiming(string PackageId, int Sequence, TimeSpan Eta, ExpressTiming ExpressTiming);

public sealed record TimingResult(
    TimeSpan LoadingComplete,
    bool DepartureReady,
    IReadOnlyList<StopTiming> Stops,
    TimeSpan? RouteEnd,
    bool ExceedsShiftEnd);

public sealed class TimingCalculationService
{
    /// <param name="orderedStops">Packages assigned to the vehicle, in stop order.</param>
    public TimingResult Calculate(Vehicle vehicle, IReadOnlyList<Package> orderedStops, TimingConstants timing)
    {
        var loadMinutes = orderedStops.Sum(p => timing.LoadMinutesFor(p.Type));
        var loadingComplete = timing.DockStart + TimeSpan.FromMinutes(loadMinutes);

        var stops = new List<StopTiming>(orderedStops.Count);
        TimeSpan? routeEnd = null;
        var eta = TimeSpan.Zero;
        var previousDepth = 0;
        for (var i = 0; i < orderedStops.Count; i++)
        {
            var p = orderedStops[i];
            eta = i == 0
                ? vehicle.DepartureTime + TimeSpan.FromMinutes(p.DepthMinutes)
                : eta + TimeSpan.FromMinutes(timing.ServiceMinutes + Math.Abs(p.DepthMinutes - previousDepth));
            previousDepth = p.DepthMinutes;
            stops.Add(new StopTiming(p.Id, i + 1, eta, ClassifyExpress(p, eta, timing)));
        }
        if (stops.Count > 0) routeEnd = eta + TimeSpan.FromMinutes(timing.ServiceMinutes);

        return new TimingResult(
            loadingComplete,
            loadingComplete <= vehicle.DepartureTime,
            stops,
            routeEnd,
            routeEnd is { } end && end > timing.ShiftEnd);
    }

    private static ExpressTiming ClassifyExpress(Package p, TimeSpan eta, TimingConstants timing)
    {
        if (p.Type != PackageType.Express || p.ExpressDeadline is not { } deadline) return ExpressTiming.NotApplicable;
        if (eta > deadline) return ExpressTiming.Late;
        return deadline - eta <= TimeSpan.FromMinutes(timing.ExpressWarningMinutes) ? ExpressTiming.AtRisk : ExpressTiming.OnTime;
    }
}
