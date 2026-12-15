using AIMapVisualization.Models;
using AIMapVisualization.Services;

namespace AIMapVisualization.Tests;

public class MarkerVisualizationServiceTests
{
	private readonly MarkerVisualizationService _service = new(new MapThresholds());

	private static LocationModel Location(double? rating = null, decimal? price = null, FoodType? foodType = null) =>
		new() { Id = "T1", Name = "Test", Category = LocationCategory.Restaurant, Rating = rating, AveragePrice = price, FoodType = foodType };

	[Theory]
	[InlineData(0, "Near", "#16A34A")]
	[InlineData(2.0, "Near", "#16A34A")]
	[InlineData(2.01, "Moderate", "#EAB308")]
	[InlineData(5.0, "Moderate", "#EAB308")]
	[InlineData(5.01, "Far", "#DC2626")]
	public void Distance_UsesConfiguredBands(double km, string expectedClass, string expectedColor)
	{
		MarkerStyle style = _service.Classify(Location(), km, VisualizationType.Distance);

		Assert.Equal(expectedClass, style.Classification);
		Assert.Equal(expectedColor, style.FillHex);
	}

	[Theory]
	[InlineData(5.0, "Excellent")]
	[InlineData(4.5, "Excellent")]
	[InlineData(4.49, "Good")]
	[InlineData(3.5, "Good")]
	[InlineData(3.49, "Average")]
	public void Rating_UsesConfiguredBands(double rating, string expectedClass)
	{
		MarkerStyle style = _service.Classify(Location(rating: rating), 1, VisualizationType.Rating);

		Assert.Equal(expectedClass, style.Classification);
	}

	[Theory]
	[InlineData(300, "Affordable", "#16A34A")]
	[InlineData(301, "Moderate", "#EAB308")]
	[InlineData(600, "Moderate", "#EAB308")]
	[InlineData(601, "Expensive", "#DC2626")]
	public void Price_UsesFixedDemoBands(int price, string expectedClass, string expectedColor)
	{
		MarkerStyle style = _service.Classify(Location(price: price), 1, VisualizationType.Price);

		Assert.Equal(expectedClass, style.Classification);
		Assert.Equal(expectedColor, style.FillHex);
	}

	[Fact]
	public void FoodType_UsesGreenForVegetarianAndOrangeForNonVegetarian()
	{
		MarkerStyle veg = _service.Classify(Location(foodType: FoodType.Vegetarian), 1, VisualizationType.FoodType);
		MarkerStyle nonVeg = _service.Classify(Location(foodType: FoodType.NonVegetarian), 1, VisualizationType.FoodType);

		Assert.Equal("#16A34A", veg.FillHex);
		Assert.Equal("#F97316", nonVeg.FillHex);
		Assert.NotEqual(veg.Code, nonVeg.Code);
	}

	[Fact]
	public void MissingValues_FallBackToNeutral()
	{
		MarkerStyle style = _service.Classify(Location(), 1, VisualizationType.Rating);

		Assert.Equal(MarkerVisualizationService.Neutral, style);
		Assert.Equal(string.Empty, style.Code);
	}

	[Theory]
	[InlineData(VisualizationType.FoodType, 2)]
	[InlineData(VisualizationType.Distance, 3)]
	[InlineData(VisualizationType.Rating, 3)]
	[InlineData(VisualizationType.Price, 3)]
	public void Legend_HasOneEntryPerClassWithDistinctCodesOrColors(VisualizationType visualization, int expectedCount)
	{
		var (title, items) = _service.BuildLegend(visualization);

		Assert.NotEmpty(title);
		Assert.Equal(expectedCount, items.Count);
		Assert.Equal(expectedCount, items.Select(i => i.Code).Distinct().Count());
	}

	[Fact]
	public void Thresholds_AreConfigurable()
	{
		var service = new MarkerVisualizationService(new MapThresholds { NearMaxKm = 1, ModerateMaxKm = 3 });

		Assert.Equal("Moderate", service.Classify(Location(), 1.5, VisualizationType.Distance).Classification);
		Assert.Equal("Far", service.Classify(Location(), 3.5, VisualizationType.Distance).Classification);
	}
}
