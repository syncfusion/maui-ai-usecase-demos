namespace GeoServiceAvailability.Models;

/// <summary>The supported service categories, their facility subtypes and display names. Single source of truth for prompts and validation.</summary>
public static class ServiceCatalog
{
	private static readonly Dictionary<ServiceCategory, string[]> SubtypesByCategory = new()
	{
		[ServiceCategory.Healthcare] = ["Hospital", "Clinic"],
		[ServiceCategory.Sports] = ["Playground", "SportsComplex", "RecreationCenter"],
		[ServiceCategory.Education] = ["School", "College"],
		[ServiceCategory.PublicTransport] = ["BusStop", "RailwayStation"]
	};

	public static IReadOnlyList<string> GetSubtypes(ServiceCategory category) => SubtypesByCategory[category];

	/// <summary>Returns the canonical subtype name when it belongs to the category (case-insensitive), otherwise null.</summary>
	public static string? NormalizeSubtype(ServiceCategory category, string subtype) =>
		SubtypesByCategory[category].FirstOrDefault(s => string.Equals(s, subtype, StringComparison.OrdinalIgnoreCase));

	public static string GetDisplayName(ServiceCategory category) => category switch
	{
		ServiceCategory.PublicTransport => "Public Transport",
		_ => category.ToString()
	};

	/// <summary>Display label for a subtype (for example "Sports Complex"), or the category name when no subtype is specified.</summary>
	public static string GetFacilityLabel(ServiceCategory category, string? subtype) => subtype switch
	{
		null => GetDisplayName(category),
		"SportsComplex" => "Sports Complex",
		"RecreationCenter" => "Recreation Center",
		"BusStop" => "Bus Stop",
		"RailwayStation" => "Railway Station",
		_ => subtype
	};

	public const string SupportedCategoriesMessage =
		"Supported categories are Healthcare, Sports, Education and Public Transport. Ask about one category at a time.";
}
