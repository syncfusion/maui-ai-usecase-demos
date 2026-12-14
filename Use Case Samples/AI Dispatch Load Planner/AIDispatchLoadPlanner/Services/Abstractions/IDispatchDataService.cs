using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

public interface IDispatchDataService
{
    Result<SeedData> Load(Stream seedJson);
    Result ValidatePackage(Package package, IEnumerable<Package> existing, IEnumerable<DeliveryRoute> routes, bool isNew = true);
    Result ValidateVehicle(Vehicle vehicle, IEnumerable<Vehicle> existing, IEnumerable<DeliveryRoute> routes, bool isNew = true);
}
