using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIMapVisualization.Models;

/// <summary>A fictional demonstration location loaded from locations.json.</summary>
public sealed class LocationModel
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public LocationCategory Category { get; init; }

	public double Latitude { get; init; }

	public double Longitude { get; init; }

	/// <summary>Null for categories without ratings (petrol stations).</summary>
	public double? Rating { get; init; }

	/// <summary>Only set for restaurants.</summary>
	public FoodType? FoodType { get; init; }

	/// <summary>Average price in INR. Only set for restaurants.</summary>
	public decimal? AveragePrice { get; init; }
}

/// <summary>The root object of locations.json.</summary>
public sealed class LocationDataFile
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		Converters = { new JsonStringEnumConverter() }
	};

	public string Notice { get; init; } = string.Empty;

	public List<LocationModel> Locations { get; init; } = [];

	public static LocationDataFile Parse(Stream stream)
	{
		LocationDataFile? file = JsonSerializer.Deserialize<LocationDataFile>(stream, JsonOptions);
		return file ?? throw new InvalidDataException("locations.json is empty.");
	}
}
