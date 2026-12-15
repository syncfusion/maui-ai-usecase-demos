namespace AIMapVisualization.Models;

/// <summary>Optional filters. A null value means the filter is not applied.</summary>
public sealed class SearchFiltersModel
{
	public FoodType? FoodType { get; init; }

	/// <summary>Only locations with a rating strictly greater than this value match.</summary>
	public double? MinimumRatingExclusive { get; init; }

	public PricePreference? PricePreference { get; init; }

	public double? MaximumDistanceKm { get; init; }
}
