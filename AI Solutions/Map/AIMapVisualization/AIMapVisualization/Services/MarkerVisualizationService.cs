using AIMapVisualization.Models;

namespace AIMapVisualization.Services;

/// <summary>Classification, symbol and colors for one marker.</summary>
/// <param name="Classification">Readable class such as "Near" or "Vegetarian". Empty for neutral markers.</param>
/// <param name="Code">One or two characters drawn on the marker as a non-color cue. Empty for neutral markers.</param>
/// <param name="FillHex">Marker fill.</param>
/// <param name="TextHex">Darker shade of the fill for text on a light background.</param>
/// <param name="TintHex">Translucent shade of the fill for chip backgrounds.</param>
public sealed record MarkerStyle(string Classification, string Code, string FillHex, string TextHex, string TintHex);

/// <summary>
/// Decides marker classes, colors and legends. The AI only picks the <see cref="VisualizationType"/>;
/// every class and color is computed here.
/// </summary>
public sealed class MarkerVisualizationService
{
	private static readonly MarkerStyle Green = new("", "", "#16A34A", "#166534", "#2616A34A");
	private static readonly MarkerStyle Yellow = new("", "", "#EAB308", "#854D0E", "#33EAB308");
	private static readonly MarkerStyle Red = new("", "", "#DC2626", "#991B1B", "#26DC2626");
	private static readonly MarkerStyle Orange = new("", "", "#F97316", "#C2410C", "#26F97316");

	public static readonly MarkerStyle Neutral = new("", "", "#64748B", "#334155", "#1A64748B");

	private readonly MapThresholds _thresholds;

	public MarkerVisualizationService(MapThresholds thresholds)
	{
		_thresholds = thresholds;
	}

	public MarkerStyle Classify(LocationModel location, double distanceKm, VisualizationType visualization) =>
		visualization switch
		{
			VisualizationType.FoodType => ClassifyFoodType(location.FoodType),
			VisualizationType.Distance => ClassifyDistance(distanceKm),
			VisualizationType.Rating => ClassifyRating(location.Rating),
			VisualizationType.Price => ClassifyPrice(location.AveragePrice),
			_ => Neutral
		};

	public (string Title, IReadOnlyList<LegendItemModel> Items) BuildLegend(VisualizationType visualization)
	{
		IEnumerable<(string Label, MarkerStyle Style)> entries = visualization switch
		{
			VisualizationType.FoodType =>
			[
				("Green - Vegetarian", ClassifyFoodType(FoodType.Vegetarian)),
				("Orange - Non-Vegetarian", ClassifyFoodType(FoodType.NonVegetarian))
			],
			VisualizationType.Distance =>
			[
				($"Green - Near (0-{_thresholds.NearMaxKm:0.#} km)", ClassifyDistance(0)),
				($"Yellow - Moderate (>{_thresholds.NearMaxKm:0.#}-{_thresholds.ModerateMaxKm:0.#} km)", ClassifyDistance(_thresholds.ModerateMaxKm)),
				($"Red - Far (>{_thresholds.ModerateMaxKm:0.#} km)", ClassifyDistance(double.MaxValue))
			],
			VisualizationType.Rating =>
			[
				($"Green - Excellent ({_thresholds.ExcellentMinRating:0.0}-5.0)", ClassifyRating(5)),
				($"Yellow - Good ({_thresholds.GoodMinRating:0.0}-<{_thresholds.ExcellentMinRating:0.0})", ClassifyRating(_thresholds.GoodMinRating)),
				($"Red - Average (below {_thresholds.GoodMinRating:0.0})", ClassifyRating(0))
			],
			VisualizationType.Price =>
			[
				($"Green - Affordable (up to \u20B9{_thresholds.AffordableMaxPrice:0})", ClassifyPrice(0)),
				($"Yellow - Moderate (\u20B9{_thresholds.AffordableMaxPrice + 1:0}-\u20B9{_thresholds.ExpensiveMinPriceExclusive:0})", ClassifyPrice(_thresholds.ExpensiveMinPriceExclusive)),
				($"Red - Expensive (above \u20B9{_thresholds.ExpensiveMinPriceExclusive:0})", ClassifyPrice(decimal.MaxValue))
			],
			_ => []
		};

		string title = visualization switch
		{
			VisualizationType.FoodType => "RESTAURANT TYPE",
			VisualizationType.Distance => "DISTANCE FROM CENTER",
			VisualizationType.Rating => "RATING",
			VisualizationType.Price => "AVERAGE PRICE",
			_ => "LEGEND"
		};

		var items = entries
			.Select(e => new LegendItemModel(e.Label, e.Style.Code, e.Style.FillHex))
			.ToList();
		return (title, items);
	}

	private static MarkerStyle ClassifyFoodType(FoodType? foodType) => foodType switch
	{
		FoodType.Vegetarian => Green with { Classification = "Vegetarian", Code = "V" },
		FoodType.NonVegetarian => Orange with { Classification = "Non-Vegetarian", Code = "N" },
		_ => Neutral
	};

	private MarkerStyle ClassifyDistance(double distanceKm)
	{
		if (distanceKm <= _thresholds.NearMaxKm)
		{
			return Green with { Classification = "Near", Code = "N" };
		}

		return distanceKm <= _thresholds.ModerateMaxKm
			? Yellow with { Classification = "Moderate", Code = "M" }
			: Red with { Classification = "Far", Code = "F" };
	}

	private MarkerStyle ClassifyRating(double? rating)
	{
		if (rating is null)
		{
			return Neutral;
		}

		if (rating >= _thresholds.ExcellentMinRating)
		{
			return Green with { Classification = "Excellent", Code = "E" };
		}

		return rating >= _thresholds.GoodMinRating
			? Yellow with { Classification = "Good", Code = "G" }
			: Red with { Classification = "Average", Code = "A" };
	}

	private MarkerStyle ClassifyPrice(decimal? price)
	{
		if (price is null)
		{
			return Neutral;
		}

		if (price <= _thresholds.AffordableMaxPrice)
		{
			return Green with { Classification = "Affordable", Code = "\u20B9" };
		}

		return price <= _thresholds.ExpensiveMinPriceExclusive
			? Yellow with { Classification = "Moderate", Code = "\u20B9\u20B9" }
			: Red with { Classification = "Expensive", Code = "\u20B9\u20B9\u20B9" };
	}
}
