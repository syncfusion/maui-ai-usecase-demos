using GeoServiceAvailability.Models;

namespace GeoServiceAvailability.Services;

/// <summary>
/// Calculates every number shown in the app: facility counts, density per 10,000 residents,
/// nearest-facility distance and a baseline availability score. Azure OpenAI never calculates metrics.
/// </summary>
public sealed class AvailabilityAnalysisService
{
	private const double EarthRadiusKm = 6371.0088;

	// One rubric for all four categories. Density matters slightly more than distance.
	private const double DensityWeight = 0.6;
	private const double DistanceWeight = 0.4;
	private const double HighThreshold = 0.70;
	private const double ModerateThreshold = 0.40;

	public AvailabilityAnalysisResult Analyze(
		IReadOnlyList<RegionModel> regions,
		IReadOnlyList<FacilityModel> facilities,
		ServiceCategory category,
		string? subtype)
	{
		List<FacilityModel> matching = facilities
			.Where(f => f.Category == category &&
				(subtype is null || string.Equals(f.Subtype, subtype, StringComparison.OrdinalIgnoreCase)))
			.ToList();

		if (matching.Count == 0)
		{
			return new AvailabilityAnalysisResult
			{
				HasData = false,
				MatchingFacilityCount = 0,
				Regions = regions.Select(r => new RegionAvailabilityModel
				{
					RegionId = r.RegionId,
					RegionName = r.Name,
					Population = r.Population
				}).ToList()
			};
		}

		var metrics = regions.Select(r =>
		{
			int count = matching.Count(f => f.RegionId == r.RegionId);

			// The nearest facility may sit in another region when this region has none.
			double nearest = matching.Min(f => HaversineKm(r.ReferenceLatitude, r.ReferenceLongitude, f.Latitude, f.Longitude));

			return (Region: r, Count: count, Density: r.Population > 0 ? (double)count / r.Population * 10000 : 0, Nearest: nearest);
		}).ToList();

		double minDensity = metrics.Min(m => m.Density);
		double maxDensity = metrics.Max(m => m.Density);
		double minDistance = metrics.Min(m => m.Nearest);
		double maxDistance = metrics.Max(m => m.Nearest);

		var results = new List<RegionAvailabilityModel>(metrics.Count);
		foreach (var m in metrics)
		{
			double densityScore = Normalize(m.Density, minDensity, maxDensity);
			double distanceScore = 1 - Normalize(m.Nearest, minDistance, maxDistance);
			double score = DensityWeight * densityScore + DistanceWeight * distanceScore;

			results.Add(new RegionAvailabilityModel
			{
				RegionId = m.Region.RegionId,
				RegionName = m.Region.Name,
				Population = m.Region.Population,
				FacilityCount = m.Count,
				FacilitiesPer10000 = Math.Round(m.Density, 2),
				NearestDistanceKm = Math.Round(m.Nearest, 1),
				BaselineScore = Math.Round(score, 3),
				BaselineLevel = ToLevel(score)
			});
		}

		return new AvailabilityAnalysisResult
		{
			HasData = true,
			MatchingFacilityCount = matching.Count,
			Regions = results
		};
	}

	public static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
	{
		double dLat = ToRadians(lat2 - lat1);
		double dLon = ToRadians(lon2 - lon1);
		double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
			Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
		return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
	}

	private static double ToRadians(double degrees) => degrees * Math.PI / 180;

	/// <summary>Min-max scaling across the eight regions. When every region has the same value the signal is neutral (0.5).</summary>
	private static double Normalize(double value, double min, double max) =>
		max - min < 1e-9 ? 0.5 : (value - min) / (max - min);

	private static AvailabilityLevel ToLevel(double score) =>
		score >= HighThreshold ? AvailabilityLevel.High :
		score >= ModerateThreshold ? AvailabilityLevel.Moderate :
		AvailabilityLevel.Low;
}
