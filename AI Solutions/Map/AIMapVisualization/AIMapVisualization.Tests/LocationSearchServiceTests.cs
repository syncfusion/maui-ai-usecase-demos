using AIMapVisualization.Models;
using AIMapVisualization.Services;

namespace AIMapVisualization.Tests;

public class LocationSearchServiceTests
{
	private static readonly IReadOnlyList<LocationModel> Locations = LoadLocations();
	private readonly LocationSearchService _service = new(new MapThresholds());

	private static IReadOnlyList<LocationModel> LoadLocations()
	{
		using FileStream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "locations.json"));
		return LocationDataFile.Parse(stream).Locations;
	}

	private static SearchIntentModel Intent(
		LocationCategory category,
		SortField sortBy,
		SortDirection order,
		SortField? secondary = null,
		VisualizationType visualization = VisualizationType.Distance,
		SearchFiltersModel? filters = null) =>
		new()
		{
			Category = category,
			Filters = filters ?? new SearchFiltersModel(),
			SortBy = sortBy,
			SortOrder = order,
			SecondarySortBy = secondary,
			Visualization = visualization
		};

	[Fact]
	public void Dataset_HasExpectedShape()
	{
		Assert.Equal(45, Locations.Count);
		Assert.Equal(20, Locations.Count(l => l.Category == LocationCategory.Restaurant));
		Assert.Equal(10, Locations.Count(l => l.Category == LocationCategory.PetrolStation));
		Assert.Equal(15, Locations.Count(l => l.Category == LocationCategory.Hotel));
		Assert.Equal(45, Locations.Select(l => l.Id).Distinct().Count());
		Assert.All(Locations, l =>
		{
			Assert.InRange(l.Latitude, 12.9, 13.2);
			Assert.InRange(l.Longitude, 80.1, 80.35);
			Assert.False(string.IsNullOrWhiteSpace(l.Name));
		});
	}

	[Fact]
	public void Dataset_SupportsRestaurantScenarios()
	{
		var restaurants = Locations.Where(l => l.Category == LocationCategory.Restaurant).ToList();

		Assert.Contains(restaurants, r => r.FoodType == FoodType.Vegetarian);
		Assert.Contains(restaurants, r => r.FoodType == FoodType.NonVegetarian);
		Assert.Contains(restaurants, r => r.AveragePrice <= 300);
		Assert.Contains(restaurants, r => r.AveragePrice > 600);
		Assert.All(restaurants, r => Assert.NotNull(r.Rating));
		Assert.All(Locations.Where(l => l.Category == LocationCategory.PetrolStation), p => Assert.Null(p.Rating));
	}

	[Fact]
	public void Haversine_ReturnsZeroForSamePoint()
	{
		double distance = LocationSearchService.HaversineKm(13.0827, 80.2707, 13.0827, 80.2707);

		Assert.Equal(0, distance, precision: 6);
	}

	[Fact]
	public void Haversine_OneDegreeOfLatitudeIsAbout111Km()
	{
		double distance = LocationSearchService.HaversineKm(13, 80, 14, 80);

		Assert.Equal(111.2, distance, precision: 1);
	}

	[Fact]
	public void BestRestaurants_RankByRatingDescendingThenDistanceAscending()
	{
		var intent = Intent(LocationCategory.Restaurant, SortField.Rating, SortDirection.Descending, SortField.Distance, VisualizationType.Rating);

		var result = _service.Search(Locations, intent);

		Assert.Equal(20, result.Count);
		for (int i = 1; i < result.Count; i++)
		{
			SearchMatch previous = result[i - 1];
			SearchMatch current = result[i];
			Assert.True(previous.Location.Rating >= current.Location.Rating);
			if (previous.Location.Rating == current.Location.Rating)
			{
				Assert.True(previous.DistanceKm <= current.DistanceKm);
			}
		}

		// REST001 and REST005 both have 4.7; REST001 is nearer, so it ranks first.
		Assert.Equal("REST009", result[0].Location.Id);
		Assert.True(result.ToList().FindIndex(m => m.Location.Id == "REST001") < result.ToList().FindIndex(m => m.Location.Id == "REST005"));
	}

	[Theory]
	[InlineData(FoodType.Vegetarian)]
	[InlineData(FoodType.NonVegetarian)]
	public void FoodTypeFilter_ReturnsOnlyThatFoodTypeSortedByRating(FoodType foodType)
	{
		var intent = Intent(LocationCategory.Restaurant, SortField.Rating, SortDirection.Descending,
			visualization: VisualizationType.FoodType, filters: new SearchFiltersModel { FoodType = foodType });

		var result = _service.Search(Locations, intent);

		Assert.Equal(10, result.Count);
		Assert.All(result, m => Assert.Equal(foodType, m.Location.FoodType));
		Assert.Equal(result.OrderByDescending(m => m.Location.Rating).ThenBy(m => m.Location.Id, StringComparer.Ordinal).Select(m => m.Location.Id),
			result.Select(m => m.Location.Id));
	}

	[Fact]
	public void NearestPetrolStations_ReturnsAllStationsNearestFirst()
	{
		var intent = Intent(LocationCategory.PetrolStation, SortField.Distance, SortDirection.Ascending);

		var result = _service.Search(Locations, intent);

		Assert.Equal(10, result.Count);
		Assert.Equal(result.Select(m => m.DistanceKm).Order(), result.Select(m => m.DistanceKm));
		Assert.Equal("PUMP001", result[0].Location.Id);
	}

	[Fact]
	public void HotelsAboveFourStars_ExcludesExactlyFourAndSortsByRating()
	{
		var intent = Intent(LocationCategory.Hotel, SortField.Rating, SortDirection.Descending,
			visualization: VisualizationType.Rating, filters: new SearchFiltersModel { MinimumRatingExclusive = 4.0 });

		var result = _service.Search(Locations, intent);

		Assert.NotEmpty(result);
		Assert.All(result, m => Assert.True(m.Location.Rating > 4.0));
		Assert.DoesNotContain(result, m => m.Location.Id is "HOTL006" or "HOTL007");
		Assert.Equal(result.Select(m => m.Location.Rating).OrderDescending(), result.Select(m => m.Location.Rating));
	}

	[Fact]
	public void AffordableRestaurants_AreAtMost300AndSortedByPriceThenRating()
	{
		var intent = Intent(LocationCategory.Restaurant, SortField.Price, SortDirection.Ascending, SortField.Rating, VisualizationType.Price,
			new SearchFiltersModel { PricePreference = PricePreference.Affordable });

		var result = _service.Search(Locations, intent);

		Assert.NotEmpty(result);
		Assert.All(result, m => Assert.True(m.Location.AveragePrice <= 300));
		Assert.Equal(result.Select(m => m.Location.AveragePrice).Order(), result.Select(m => m.Location.AveragePrice));
	}

	[Fact]
	public void ExpensiveRestaurants_AreAbove600AndSortedByPriceDescending()
	{
		var intent = Intent(LocationCategory.Restaurant, SortField.Price, SortDirection.Descending, null, VisualizationType.Price,
			new SearchFiltersModel { PricePreference = PricePreference.Expensive });

		var result = _service.Search(Locations, intent);

		Assert.NotEmpty(result);
		Assert.All(result, m => Assert.True(m.Location.AveragePrice > 600));
		Assert.Equal("REST012", result[0].Location.Id);
		Assert.Equal(result.Select(m => m.Location.AveragePrice).OrderDescending(), result.Select(m => m.Location.AveragePrice));
	}

	[Fact]
	public void MaximumDistanceFilter_KeepsOnlyNearbyLocations()
	{
		var intent = Intent(LocationCategory.Restaurant, SortField.Distance, SortDirection.Ascending,
			filters: new SearchFiltersModel { MaximumDistanceKm = 3 });

		var result = _service.Search(Locations, intent);

		Assert.NotEmpty(result);
		Assert.All(result, m => Assert.True(m.DistanceKm <= 3));
	}

	[Fact]
	public void Search_IsDeterministicAndDoesNotChangeTheDataset()
	{
		var before = Locations.Select(l => (l.Id, l.Rating, l.AveragePrice)).ToList();
		var intent = Intent(LocationCategory.Hotel, SortField.Rating, SortDirection.Descending);

		var first = _service.Search(Locations, intent).Select(m => m.Location.Id);
		var second = _service.Search(Locations.Reverse().ToList(), intent).Select(m => m.Location.Id);

		Assert.Equal(first, second);
		Assert.Equal(before, Locations.Select(l => (l.Id, l.Rating, l.AveragePrice)).ToList());
	}

	[Fact]
	public void TiesAreBrokenByLocationId()
	{
		var intent = Intent(LocationCategory.Hotel, SortField.Rating, SortDirection.Descending);

		var ids = _service.Search(Locations, intent).Select(m => m.Location.Id).ToList();

		Assert.True(ids.IndexOf("HOTL006") < ids.IndexOf("HOTL007"));
	}

	[Fact]
	public void GetAll_ReturnsEveryLocationNearestFirst()
	{
		var result = _service.GetAll(Locations);

		Assert.Equal(45, result.Count);
		Assert.Equal(result.Select(m => m.DistanceKm).Order(), result.Select(m => m.DistanceKm));
	}
}
