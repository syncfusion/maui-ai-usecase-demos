using AIMapVisualization.Models;

namespace AIMapVisualization.Services;

/// <summary>Loads the demonstration dataset from Resources/Raw/locations.json once and caches it.</summary>
public sealed class LocationDataService
{
	private IReadOnlyList<LocationModel>? _locations;

	public async Task<IReadOnlyList<LocationModel>> GetLocationsAsync()
	{
		if (_locations is not null)
		{
			return _locations;
		}

		await using Stream stream = await FileSystem.OpenAppPackageFileAsync("locations.json");
		return _locations = LocationDataFile.Parse(stream).Locations.AsReadOnly();
	}
}
