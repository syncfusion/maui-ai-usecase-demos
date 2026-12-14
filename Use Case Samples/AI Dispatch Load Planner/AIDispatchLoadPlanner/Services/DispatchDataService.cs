using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

/// <summary>Loads the seed JSON and validates the shape of package/vehicle input.</summary>
public sealed partial class DispatchDataService : IDispatchDataService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [GeneratedRegex(@"^PKG-\d{4}$")] private static partial Regex PackageIdPattern();
    [GeneratedRegex(@"^VH-\d{2}$")] private static partial Regex VehicleIdPattern();

    public Result<SeedData> Load(Stream seedJson)
    {
        SeedDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<SeedDto>(seedJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            return Result<SeedData>.Failure($"Seed data is not valid JSON: {ex.Message}");
        }
        if (dto is null) return Result<SeedData>.Failure("Seed data is empty.");

        var errors = new List<string>();
        var timing = ParseTiming(dto.Timing, errors);

        var routes = (dto.Routes ?? new()).Select(r => new DeliveryRoute
        {
            Id = r.Id ?? "", Name = r.Name ?? "", Description = r.Description ?? "", Zone = r.Zone ?? ""
        }).ToList();

        var vehicles = new List<Vehicle>();
        foreach (var v in dto.Vehicles ?? new())
        {
            if (!TimeFormat.TryParse(v.Departure, out var departure))
                errors.Add($"Vehicle {v.Id}: departure '{v.Departure}' is not a valid 12-hour time.");
            vehicles.Add(new Vehicle
            {
                Id = v.Id ?? "", Name = v.Name ?? "", Color = v.Color ?? "",
                ServiceRouteIds = v.RouteIds ?? new(), DepartureTime = departure,
                MaxWeightLb = v.MaxWeightLb, MaxVolumeCuFt = v.MaxVolumeCuFt,
                Capabilities = v.Capabilities ?? new(), Status = v.Status, Notes = v.Notes ?? ""
            });
        }

        var packages = new List<Package>();
        foreach (var p in dto.Packages ?? new())
        {
            TimeSpan? deadline = null;
            if (!string.IsNullOrWhiteSpace(p.ExpressDeadline))
            {
                if (TimeFormat.TryParse(p.ExpressDeadline, out var d)) deadline = d;
                else errors.Add($"Package {p.Id}: express deadline '{p.ExpressDeadline}' is not a valid 12-hour time.");
            }
            packages.Add(new Package
            {
                Id = p.Id ?? "", Destination = p.Destination ?? "", WeightLb = p.WeightLb, VolumeCuFt = p.VolumeCuFt,
                Type = p.Type, RouteId = p.RouteId ?? "", DepthMinutes = p.DepthMinutes, ExpressDeadline = deadline,
                HandlingNotes = p.HandlingNotes ?? "", Notes = p.Notes ?? ""
            });
        }

        foreach (var r in routes)
            if (string.IsNullOrWhiteSpace(r.Id) || string.IsNullOrWhiteSpace(r.Name))
                errors.Add("Every route needs an id and a name.");
        if (routes.GroupBy(r => r.Id).Any(g => g.Count() > 1)) errors.Add("Route ids must be unique.");

        var accepted = new List<Package>();
        foreach (var p in packages)
        {
            var r = ValidatePackage(p, accepted, routes);
            if (r.IsSuccess) accepted.Add(p); else errors.AddRange(r.Errors);
        }
        var acceptedVehicles = new List<Vehicle>();
        foreach (var v in vehicles)
        {
            var r = ValidateVehicle(v, acceptedVehicles, routes);
            if (r.IsSuccess) acceptedVehicles.Add(v); else errors.AddRange(r.Errors);
        }

        return errors.Count > 0
            ? Result<SeedData>.Failure(errors)
            : Result<SeedData>.Success(new SeedData(routes, vehicles, packages, timing));
    }

    public Result ValidatePackage(Package package, IEnumerable<Package> existing, IEnumerable<DeliveryRoute> routes, bool isNew = true)
    {
        var e = new List<string>();
        var label = string.IsNullOrWhiteSpace(package.Id) ? "Package" : $"Package {package.Id}";
        if (!PackageIdPattern().IsMatch(package.Id ?? "")) e.Add($"{label}: id must look like PKG-1234.");
        else if (isNew && existing.Any(p => p.Id == package.Id)) e.Add($"{label}: id already exists.");
        if (string.IsNullOrWhiteSpace(package.Destination)) e.Add($"{label}: destination is required.");
        if (!(package.WeightLb > 0)) e.Add($"{label}: weight must be greater than zero.");
        if (!(package.VolumeCuFt > 0)) e.Add($"{label}: volume must be greater than zero.");
        if (package.DepthMinutes <= 0) e.Add($"{label}: route depth must be greater than zero.");
        if (!Enum.IsDefined(package.Type)) e.Add($"{label}: type is not valid.");
        if (!routes.Any(r => r.Id == package.RouteId)) e.Add($"{label}: route '{package.RouteId}' does not exist.");
        if (package.Type == PackageType.Express && package.ExpressDeadline is null)
            e.Add($"{label}: Express packages need a delivery deadline.");
        return e.Count == 0 ? Result.Success() : Result.Failure(e);
    }

    public Result ValidateVehicle(Vehicle vehicle, IEnumerable<Vehicle> existing, IEnumerable<DeliveryRoute> routes, bool isNew = true)
    {
        var e = new List<string>();
        var label = string.IsNullOrWhiteSpace(vehicle.Id) ? "Vehicle" : $"Vehicle {vehicle.Id}";
        if (!VehicleIdPattern().IsMatch(vehicle.Id ?? "")) e.Add($"{label}: id must look like VH-01.");
        else if (isNew && existing.Any(v => v.Id == vehicle.Id)) e.Add($"{label}: id already exists.");
        if (string.IsNullOrWhiteSpace(vehicle.Name)) e.Add($"{label}: name is required.");
        if (vehicle.ServiceRouteIds.Count == 0) e.Add($"{label}: at least one route is required.");
        foreach (var routeId in vehicle.ServiceRouteIds)
            if (!routes.Any(r => r.Id == routeId)) e.Add($"{label}: route '{routeId}' does not exist.");
        if (!(vehicle.MaxWeightLb > 0)) e.Add($"{label}: maximum weight must be greater than zero.");
        if (!(vehicle.MaxVolumeCuFt > 0)) e.Add($"{label}: maximum volume must be greater than zero.");
        if (!Enum.IsDefined(vehicle.Status)) e.Add($"{label}: status is not valid.");
        return e.Count == 0 ? Result.Success() : Result.Failure(e);
    }

    private static TimingConstants ParseTiming(TimingDto? t, List<string> errors)
    {
        var defaults = new TimingConstants();
        if (t is null) return defaults;
        var dock = defaults.DockStart;
        var shift = defaults.ShiftEnd;
        if (t.DockStart is not null && !TimeFormat.TryParse(t.DockStart, out dock))
            errors.Add($"Timing: dock start '{t.DockStart}' is not a valid 12-hour time.");
        if (t.ShiftEnd is not null && !TimeFormat.TryParse(t.ShiftEnd, out shift))
            errors.Add($"Timing: shift end '{t.ShiftEnd}' is not a valid 12-hour time.");
        if (t.ServiceMinutes is < 0) errors.Add("Timing: service minutes cannot be negative.");
        return defaults with
        {
            DockStart = dock,
            ShiftEnd = shift,
            ServiceMinutes = t.ServiceMinutes ?? defaults.ServiceMinutes,
            ExpressWarningMinutes = t.ExpressWarningMinutes ?? defaults.ExpressWarningMinutes,
            LoadMinutes = t.LoadMinutes is { Count: > 0 } ? t.LoadMinutes : defaults.LoadMinutes
        };
    }

    private sealed class SeedDto
    {
        public TimingDto? Timing { get; set; }
        public List<RouteDto>? Routes { get; set; }
        public List<VehicleDto>? Vehicles { get; set; }
        public List<PackageDto>? Packages { get; set; }
    }
    private sealed class TimingDto
    {
        public string? DockStart { get; set; }
        public int? ServiceMinutes { get; set; }
        public string? ShiftEnd { get; set; }
        public int? ExpressWarningMinutes { get; set; }
        public Dictionary<PackageType, int>? LoadMinutes { get; set; }
    }
    private sealed class RouteDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Zone { get; set; }
    }
    private sealed class VehicleDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Color { get; set; }
        public List<string>? RouteIds { get; set; }
        public string? Departure { get; set; }
        public double MaxWeightLb { get; set; }
        public double MaxVolumeCuFt { get; set; }
        public List<VehicleCapability>? Capabilities { get; set; }
        public VehicleStatus Status { get; set; }
        public string? Notes { get; set; }
    }
    private sealed class PackageDto
    {
        public string? Id { get; set; }
        public string? Destination { get; set; }
        public double WeightLb { get; set; }
        public double VolumeCuFt { get; set; }
        public PackageType Type { get; set; }
        public string? RouteId { get; set; }
        public int DepthMinutes { get; set; }
        public string? ExpressDeadline { get; set; }
        public string? HandlingNotes { get; set; }
        public string? Notes { get; set; }
    }
}
