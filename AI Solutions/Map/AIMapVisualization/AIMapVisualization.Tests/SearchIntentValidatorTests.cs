using AIMapVisualization.Models;
using AIMapVisualization.Services;

namespace AIMapVisualization.Tests;

public class SearchIntentValidatorTests
{
	private static string Supported(
		string category = "Restaurant",
		string foodType = "null",
		string minRating = "null",
		string price = "null",
		string maxDistance = "null",
		string sortBy = "Rating",
		string sortOrder = "Descending",
		string secondary = "null",
		string visualization = "Rating") =>
		$$$"""
		{"status":"Supported","intent":{"category":"{{{category}}}","filters":{"foodType":{{{foodType}}},"minimumRatingExclusive":{{{minRating}}},"pricePreference":{{{price}}},"maximumDistanceKm":{{{maxDistance}}}},"sortBy":"{{{sortBy}}}","sortOrder":"{{{sortOrder}}}","secondarySortBy":{{{secondary}}},"visualization":"{{{visualization}}}"}}
		""";

	[Fact]
	public void ValidResponse_IsParsed()
	{
		SearchIntentResult result = SearchIntentValidator.Parse(Supported(secondary: "\"Distance\""));

		Assert.True(result.IsSupported);
		SearchIntentModel intent = result.Intent!;
		Assert.Equal(LocationCategory.Restaurant, intent.Category);
		Assert.Equal(SortField.Rating, intent.SortBy);
		Assert.Equal(SortDirection.Descending, intent.SortOrder);
		Assert.Equal(SortField.Distance, intent.SecondarySortBy);
		Assert.Equal(VisualizationType.Rating, intent.Visualization);
		Assert.Null(intent.Filters.FoodType);
	}

	[Fact]
	public void HotelAboveFourStars_ParsesRatingFilter()
	{
		SearchIntentResult result = SearchIntentValidator.Parse(Supported(category: "Hotel", minRating: "4.0"));

		Assert.Equal(4.0, result.Intent!.Filters.MinimumRatingExclusive);
	}

	[Fact]
	public void VegetarianRestaurants_ParsesFoodTypeAndVisualization()
	{
		SearchIntentResult result = SearchIntentValidator.Parse(Supported(foodType: "\"Vegetarian\"", visualization: "FoodType"));

		Assert.Equal(FoodType.Vegetarian, result.Intent!.Filters.FoodType);
		Assert.Equal(VisualizationType.FoodType, result.Intent.Visualization);
	}

	[Fact]
	public void PetrolStation_WithDistanceOnly_IsValid()
	{
		SearchIntentResult result = SearchIntentValidator.Parse(
			Supported(category: "PetrolStation", sortBy: "Distance", sortOrder: "Ascending", visualization: "Distance"));

		Assert.True(result.IsSupported);
	}

	[Fact]
	public void UnsupportedResponse_CarriesMessage()
	{
		SearchIntentResult result = SearchIntentValidator.Parse(
			"""{"status":"Unsupported","message":"This sample supports restaurants, petrol stations, and hotels."}""");

		Assert.False(result.IsSupported);
		Assert.Equal("This sample supports restaurants, petrol stations, and hotels.", result.Message);
	}

	[Theory]
	[InlineData("not json")]
	[InlineData("[]")]
	[InlineData("""{"status":"Maybe"}""")]
	[InlineData("""{"status":"Unsupported"}""")]
	[InlineData("""{"status":"Unsupported","message":"  "}""")]
	[InlineData("""{"status":"Unsupported","message":"x","intent":null}""")]
	[InlineData("""{"status":"Supported"}""")]
	public void MalformedEnvelope_IsRejected(string json)
	{
		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Fact]
	public void ExtraIntentProperty_IsRejected()
	{
		string json = Supported().Replace("\"visualization\":\"Rating\"", "\"visualization\":\"Rating\",\"color\":\"red\"");

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Fact]
	public void ExtraFilterProperty_IsRejected()
	{
		string json = Supported().Replace("\"maximumDistanceKm\":null", "\"maximumDistanceKm\":null,\"limit\":3");

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Fact]
	public void MissingIntentProperty_IsRejected()
	{
		string json = Supported().Replace(",\"secondarySortBy\":null", string.Empty);

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Theory]
	[InlineData("Cafe", "Rating", "Descending", "Rating")]
	[InlineData("restaurant", "Rating", "Descending", "Rating")]
	[InlineData("Restaurant", "Name", "Descending", "Rating")]
	[InlineData("Restaurant", "Rating", "Up", "Rating")]
	[InlineData("Restaurant", "Rating", "Descending", "Color")]
	[InlineData("Restaurant", "1", "Descending", "Rating")]
	public void UnsupportedEnumValue_IsRejected(string category, string sortBy, string sortOrder, string visualization)
	{
		string json = Supported(category: category, sortBy: sortBy, sortOrder: sortOrder, visualization: visualization);

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Theory]
	[InlineData("5.5")]
	[InlineData("-1")]
	[InlineData("\"4\"")]
	public void RatingOutOfRangeOrWrongType_IsRejected(string rating)
	{
		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(Supported(minRating: rating)));
	}

	[Theory]
	[InlineData("0")]
	[InlineData("-3")]
	public void NonPositiveDistance_IsRejected(string distance)
	{
		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(Supported(maxDistance: distance)));
	}

	[Fact]
	public void SecondarySortEqualToPrimary_IsRejected()
	{
		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(Supported(secondary: "\"Rating\"")));
	}

	[Theory]
	[InlineData("Hotel", "\"Vegetarian\"", "null", "Rating", "Rating")]
	[InlineData("Hotel", "null", "\"Affordable\"", "Rating", "Rating")]
	[InlineData("Hotel", "null", "null", "Price", "Rating")]
	[InlineData("Hotel", "null", "null", "Rating", "Price")]
	[InlineData("Hotel", "null", "null", "Rating", "FoodType")]
	[InlineData("PetrolStation", "null", "null", "Rating", "Distance")]
	[InlineData("PetrolStation", "null", "null", "Distance", "Rating")]
	public void IncompatibleCategoryCombinations_AreRejected(string category, string foodType, string price, string sortBy, string visualization)
	{
		string json = Supported(category: category, foodType: foodType, price: price, sortBy: sortBy, visualization: visualization);

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}

	[Fact]
	public void PetrolStationRatingFilter_IsRejected()
	{
		string json = Supported(category: "PetrolStation", minRating: "3", sortBy: "Distance", visualization: "Distance");

		Assert.Throws<AIServiceException>(() => SearchIntentValidator.Parse(json));
	}
}
