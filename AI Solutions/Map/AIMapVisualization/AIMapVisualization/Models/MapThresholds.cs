namespace AIMapVisualization.Models;

/// <summary>
/// Sample-specific thresholds shared by filtering and marker classification.
/// Prices are in INR and are demonstration values, not market classifications.
/// </summary>
public sealed class MapThresholds
{
	/// <summary>Distances up to this value (km) are Near.</summary>
	public double NearMaxKm { get; init; } = 2;

	/// <summary>Distances up to this value (km) are Moderate; anything farther is Far.</summary>
	public double ModerateMaxKm { get; init; } = 5;

	/// <summary>Ratings at or above this value are Excellent.</summary>
	public double ExcellentMinRating { get; init; } = 4.5;

	/// <summary>Ratings at or above this value (and below Excellent) are Good.</summary>
	public double GoodMinRating { get; init; } = 3.5;

	/// <summary>Prices up to this value are Affordable.</summary>
	public decimal AffordableMaxPrice { get; init; } = 300;

	/// <summary>Prices above this value are Expensive; prices in between are Moderate.</summary>
	public decimal ExpensiveMinPriceExclusive { get; init; } = 600;
}
