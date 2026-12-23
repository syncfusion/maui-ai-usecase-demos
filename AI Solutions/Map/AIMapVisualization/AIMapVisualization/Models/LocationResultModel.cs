using System.Globalization;
using AIMapVisualization.Services;

namespace AIMapVisualization.Models;

/// <summary>One ranked row of the results list. Display text is prepared here so XAML stays declarative.</summary>
public sealed class LocationResultModel
{
	private static readonly CultureInfo Inr = CultureInfo.GetCultureInfo("en-IN");

	public required LocationModel Location { get; init; }

	public required int Rank { get; init; }

	public required double DistanceKm { get; init; }

	public required MarkerStyle Style { get; init; }

	public string Id => Location.Id;

	public string Name => Location.Name;

	public string RankText => $"#{Rank}";

	public string CategoryText => Location.Category switch
	{
		LocationCategory.Restaurant => Location.FoodType switch
		{
			FoodType.Vegetarian => "Vegetarian Restaurant",
			FoodType.NonVegetarian => "Non-Vegetarian Restaurant",
			_ => "Restaurant"
		},
		LocationCategory.PetrolStation => "Petrol Station",
		_ => "Hotel"
	};

	public bool HasRating => Location.Rating is not null;

	public string RatingText => Location.Rating is { } rating ? $"\u2605 {rating:0.0}" : string.Empty;

	public string DistanceText => $"{DistanceKm:0.0} km";

	public bool HasPrice => Location.AveragePrice is not null;

	public string PriceText => Location.AveragePrice is { } price
		? $"\u20B9{price.ToString("N0", Inr)} avg."
		: string.Empty;

	/// <summary>Rating, distance and price joined for compact display, for example "★ 4.8 | 1.2 km | ₹250 avg.".</summary>
	public string SummaryText => string.Join(" | ",
		new[] { RatingText, DistanceText, PriceText }.Where(part => part.Length > 0));

	public bool HasClassification => Style.Classification.Length > 0;

	public string ClassificationText => Style.Classification;

	public string ClassificationCode => Style.Code;

	public string AccentColor => Style.FillHex;

	public string AccentTextColor => Style.TextHex;

	public string AccentTintColor => Style.TintHex;
}
