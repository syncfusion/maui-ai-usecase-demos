namespace AIMapVisualization.Models;

public enum LocationCategory
{
	Restaurant,
	PetrolStation,
	Hotel
}

public enum FoodType
{
	Vegetarian,
	NonVegetarian
}

public enum PricePreference
{
	Affordable,
	Expensive
}

public enum SortField
{
	Rating,
	Distance,
	Price
}

public enum SortDirection
{
	Ascending,
	Descending
}

public enum VisualizationType
{
	FoodType,
	Distance,
	Rating,
	Price
}
