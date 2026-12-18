using System.Text.Json;
using System.Text.Json.Serialization;
using GeoServiceAvailability.Models;

namespace GeoServiceAvailability.Services;

public sealed class GeographicDataException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The demonstration dataset: regions, facilities and the raw GeoJSON for the shape layer.</summary>
public sealed record GeographicData(
	IReadOnlyList<RegionModel> Regions,
	IReadOnlyList<FacilityModel> Facilities,
	byte[] GeoJson);

/// <summary>Loads Resources/Raw/chennai-regions.geojson, regions.json and facilities.json once and validates that they agree.</summary>
public sealed class LocationDataService
{
	private const string GeoJsonAsset = "chennai-regions.geojson";
	private const string RegionsAsset = "regions.json";
	private const string FacilitiesAsset = "facilities.json";
	public const int ExpectedRegionCount = 8;

	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		Converters = { new JsonStringEnumConverter() }
	};

	private GeographicData? _data;

	public async Task<GeographicData> LoadAsync()
	{
		if (_data is not null)
		{
			return _data;
		}

		try
		{
			byte[] regions = await ReadAssetAsync(RegionsAsset);
			byte[] facilities = await ReadAssetAsync(FacilitiesAsset);
			byte[] geoJson = await ReadAssetAsync(GeoJsonAsset);
			return _data = Parse(regions, facilities, geoJson);
		}
		catch (GeographicDataException)
		{
			throw;
		}
		catch (Exception ex) when (ex is IOException or JsonException or FileNotFoundException)
		{
			throw new GeographicDataException("The geographic data could not be loaded. Check the files in Resources/Raw.", ex);
		}
	}

	public static GeographicData Parse(byte[] regionsJson, byte[] facilitiesJson, byte[] geoJson)
	{
		List<RegionModel> regions = JsonSerializer.Deserialize<RegionsFile>(regionsJson, JsonOptions)?.Regions ?? [];
		List<FacilityModel> facilities = JsonSerializer.Deserialize<FacilitiesFile>(facilitiesJson, JsonOptions)?.Facilities ?? [];

		if (regions.Count != ExpectedRegionCount || regions.Select(r => r.RegionId).Distinct().Count() != ExpectedRegionCount)
		{
			throw new GeographicDataException($"regions.json must contain exactly {ExpectedRegionCount} unique regions.");
		}

		HashSet<string> shapeIds = ReadShapeIds(geoJson);
		if (!shapeIds.SetEquals(regions.Select(r => r.RegionId)))
		{
			throw new GeographicDataException("The region IDs in chennai-regions.geojson do not match regions.json.");
		}

		HashSet<string> regionIds = regions.Select(r => r.RegionId).ToHashSet();
		if (facilities.Any(f => !regionIds.Contains(f.RegionId)))
		{
			throw new GeographicDataException("facilities.json references a region that does not exist.");
		}

		return new GeographicData(regions, facilities, geoJson);
	}

	private static HashSet<string> ReadShapeIds(byte[] geoJson)
	{
		using JsonDocument document = JsonDocument.Parse(geoJson);
		if (!document.RootElement.TryGetProperty("features", out JsonElement features) || features.ValueKind != JsonValueKind.Array)
		{
			throw new GeographicDataException("chennai-regions.geojson does not contain a feature collection.");
		}

		var ids = new HashSet<string>();
		foreach (JsonElement feature in features.EnumerateArray())
		{
			if (!feature.TryGetProperty("properties", out JsonElement props) ||
				!props.TryGetProperty("regionId", out JsonElement id) ||
				id.GetString() is not { Length: > 0 } value ||
				!ids.Add(value))
			{
				throw new GeographicDataException("Every GeoJSON feature needs a unique \"regionId\" property.");
			}
		}

		return ids;
	}

	private static async Task<byte[]> ReadAssetAsync(string name)
	{
		await using Stream stream = await FileSystem.OpenAppPackageFileAsync(name);
		using var buffer = new MemoryStream();
		await stream.CopyToAsync(buffer);
		return buffer.ToArray();
	}

	private sealed class RegionsFile
	{
		public List<RegionModel> Regions { get; set; } = [];
	}

	private sealed class FacilitiesFile
	{
		public List<FacilityModel> Facilities { get; set; } = [];
	}
}
