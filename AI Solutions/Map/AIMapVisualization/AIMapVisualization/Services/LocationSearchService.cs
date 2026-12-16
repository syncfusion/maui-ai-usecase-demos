using AIMapVisualization.Models;

namespace AIMapVisualization.Services;

public sealed record SearchMatch(LocationModel Location, double DistanceKm);

/// <summary>
/// Deterministic filtering, distance calculation and ranking. It only reads the dataset
/// and only follows the closed set of options in <see cref="SearchIntentModel"/>.
/// </summary>
public sealed class LocationSearchService
{
	public const double ReferenceLatitude = 13.0827;
	public const double ReferenceLongitude = 80.2707;

	private const double EarthRadiusKm = 6371.0088;

	private readonly MapThresholds _thresholds;

	public LocationSearchService(MapThresholds thresholds)
	{
		_thresholds = thresholds;
	}

	/// <summary>Every location, nearest first. Used before the first search.</summary>
	public IReadOnlyList<SearchMatch> GetAll(IEnumerable<LocationModel> locations) =>
		locations
			.Select(ToMatch)
			.OrderBy(m => m.DistanceKm)
			.ThenBy(m => m.Location.Id, StringComparer.Ordinal)
			.ToList();

	public IReadOnlyList<SearchMatch> Search(IEnumerable<LocationModel> locations, SearchIntentModel intent)
	{
		SearchFiltersModel filters = intent.Filters;

		IEnumerable<SearchMatch> query = locations
			.Where(l => l.Category == intent.Category)
			.Select(ToMatch);

		if (filters.FoodType is { } foodType)
		{
			query = query.Where(m => m.Location.FoodType == foodType);
		}

		if (filters.MinimumRatingExclusive is { } minRating)
		{
			query = query.Where(m => m.Location.Rating > minRating);
		}

		if (filters.MaximumDistanceKm is { } maxDistance)
		{
			query = query.Where(m => m.DistanceKm <= maxDistance);
		}

		query = filters.PricePreference switch
		{
			PricePreference.Affordable => query.Where(m => m.Location.AveragePrice <= _thresholds.AffordableMaxPrice),
			PricePreference.Expensive => query.Where(m => m.Location.AveragePrice > _thresholds.ExpensiveMinPriceExclusive),
			_ => query
		};

		IOrderedEnumerable<SearchMatch> ordered = OrderBy(query, intent.SortBy, intent.SortOrder);

		if (intent.SecondarySortBy is { } secondary)
		{
			ordered = ThenBy(ordered, secondary, GetSecondaryDirection(secondary));
		}

		return ordered
			.ThenBy(m => m.Location.Id, StringComparer.Ordinal)
			.ToList();
	}

	/// <summary>Approved direction for a secondary sort: best rating first, nearest first, cheapest first.</summary>
	public static SortDirection GetSecondaryDirection(SortField field) =>
		field == SortField.Rating ? SortDirection.Descending : SortDirection.Ascending;

	/// <summary>Great-circle distance between two points using the Haversine formula.</summary>
	public static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
	{
		double dLat = ToRadians(lat2 - lat1);
		double dLon = ToRadians(lon2 - lon1);
		double a = Math.Pow(Math.Sin(dLat / 2), 2) +
			Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
		return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
	}

	private static SearchMatch ToMatch(LocationModel location) =>
		new(location, HaversineKm(ReferenceLatitude, ReferenceLongitude, location.Latitude, location.Longitude));

	private static double ToRadians(double degrees) => degrees * Math.PI / 180;

	private static IOrderedEnumerable<SearchMatch> OrderBy(IEnumerable<SearchMatch> source, SortField field, SortDirection direction) =>
		direction == SortDirection.Ascending
			? source.OrderBy(m => SortKey(m, field, direction))
			: source.OrderByDescending(m => SortKey(m, field, direction));

	private static IOrderedEnumerable<SearchMatch> ThenBy(IOrderedEnumerable<SearchMatch> source, SortField field, SortDirection direction) =>
		direction == SortDirection.Ascending
			? source.ThenBy(m => SortKey(m, field, direction))
			: source.ThenByDescending(m => SortKey(m, field, direction));

	/// <summary>Missing values (for example a petrol station rating) always sort last.</summary>
	private static double SortKey(SearchMatch match, SortField field, SortDirection direction)
	{
		double? value = field switch
		{
			SortField.Rating => match.Location.Rating,
			SortField.Distance => match.DistanceKm,
			SortField.Price => match.Location.AveragePrice is { } price ? (double)price : null,
			_ => null
		};

		return value ?? (direction == SortDirection.Ascending ? double.PositiveInfinity : double.NegativeInfinity);
	}
}
