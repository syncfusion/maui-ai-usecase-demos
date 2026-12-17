using System.Text.Json;
using AIMapVisualization.Models;

namespace AIMapVisualization.Services;

/// <summary>
/// Strictly parses and validates the AI response. Anything outside the agreed schema is rejected
/// with an <see cref="AIServiceException"/>; nothing is guessed or repaired.
/// </summary>
public static class SearchIntentValidator
{
	private static readonly string[] IntentProperties =
		["category", "filters", "sortBy", "sortOrder", "secondarySortBy", "visualization"];

	private static readonly string[] FilterProperties =
		["foodType", "minimumRatingExclusive", "pricePreference", "maximumDistanceKm"];

	public static SearchIntentResult Parse(string json)
	{
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(json);
		}
		catch (JsonException ex)
		{
			throw Invalid("the response was not valid JSON", ex);
		}

		using (document)
		{
			JsonElement root = document.RootElement;
			RequireObject(root, "response");

			string status = ReadString(root, "status");
			switch (status)
			{
				case "Unsupported":
					RequireOnly(root, "response", "status", "message");
					string message = ReadString(root, "message");
					if (string.IsNullOrWhiteSpace(message))
					{
						throw Invalid("the unsupported response had no message");
					}

					return SearchIntentResult.Unsupported(message.Trim());

				case "Supported":
					RequireOnly(root, "response", "status", "intent");
					SearchIntentModel intent = ParseIntent(Require(root, "intent"));
					Validate(intent);
					return SearchIntentResult.Supported(intent);

				default:
					throw Invalid($"unknown status '{status}'");
			}
		}
	}

	/// <summary>Rejects incompatible category, filter, sort and visualization combinations.</summary>
	public static void Validate(SearchIntentModel intent)
	{
		SearchFiltersModel filters = intent.Filters;

		if (filters.MinimumRatingExclusive is < 0 or > 5)
		{
			throw Invalid("minimumRatingExclusive must be between 0 and 5");
		}

		if (filters.MaximumDistanceKm is <= 0)
		{
			throw Invalid("maximumDistanceKm must be greater than 0");
		}

		bool hasRatings = intent.Category != LocationCategory.PetrolStation;
		bool hasPrices = intent.Category == LocationCategory.Restaurant;

		if (filters.FoodType is not null && intent.Category != LocationCategory.Restaurant)
		{
			throw Invalid("foodType only applies to restaurants");
		}

		if (filters.PricePreference is not null && !hasPrices)
		{
			throw Invalid("pricePreference only applies to restaurants");
		}

		if (filters.MinimumRatingExclusive is not null && !hasRatings)
		{
			throw Invalid("petrol stations have no ratings");
		}

		RequireSortField(intent.SortBy, "sortBy");

		if (intent.SecondarySortBy is { } secondary)
		{
			RequireSortField(secondary, "secondarySortBy");
			if (secondary == intent.SortBy)
			{
				throw Invalid("secondarySortBy must differ from sortBy");
			}
		}

		switch (intent.Visualization)
		{
			case VisualizationType.FoodType when intent.Category != LocationCategory.Restaurant:
				throw Invalid("FoodType visualization only applies to restaurants");
			case VisualizationType.Rating when !hasRatings:
				throw Invalid("Rating visualization does not apply to petrol stations");
			case VisualizationType.Price when !hasPrices:
				throw Invalid("Price visualization only applies to restaurants");
		}

		void RequireSortField(SortField field, string name)
		{
			if ((field == SortField.Rating && !hasRatings) || (field == SortField.Price && !hasPrices))
			{
				throw Invalid($"{name} {field} does not apply to {intent.Category}");
			}
		}
	}

	private static SearchIntentModel ParseIntent(JsonElement intent)
	{
		RequireObject(intent, "intent");
		RequireOnly(intent, "intent", IntentProperties);

		JsonElement filters = Require(intent, "filters");
		RequireObject(filters, "filters");
		RequireOnly(filters, "filters", FilterProperties);

		return new SearchIntentModel
		{
			Category = ReadEnum<LocationCategory>(intent, "category", nullable: false)!.Value,
			Filters = new SearchFiltersModel
			{
				FoodType = ReadEnum<FoodType>(filters, "foodType", nullable: true),
				MinimumRatingExclusive = ReadNumber(filters, "minimumRatingExclusive"),
				PricePreference = ReadEnum<PricePreference>(filters, "pricePreference", nullable: true),
				MaximumDistanceKm = ReadNumber(filters, "maximumDistanceKm")
			},
			SortBy = ReadEnum<SortField>(intent, "sortBy", nullable: false)!.Value,
			SortOrder = ReadEnum<SortDirection>(intent, "sortOrder", nullable: false)!.Value,
			SecondarySortBy = ReadEnum<SortField>(intent, "secondarySortBy", nullable: true),
			Visualization = ReadEnum<VisualizationType>(intent, "visualization", nullable: false)!.Value
		};
	}

	private static JsonElement Require(JsonElement parent, string name) =>
		parent.TryGetProperty(name, out JsonElement value)
			? value
			: throw Invalid($"missing property '{name}'");

	private static void RequireObject(JsonElement element, string name)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			throw Invalid($"'{name}' must be an object");
		}
	}

	private static void RequireOnly(JsonElement element, string name, params string[] allowed)
	{
		foreach (JsonProperty property in element.EnumerateObject())
		{
			if (!allowed.Contains(property.Name, StringComparer.Ordinal))
			{
				throw Invalid($"unsupported property '{property.Name}' in {name}");
			}
		}

		foreach (string required in allowed)
		{
			if (!element.TryGetProperty(required, out _))
			{
				throw Invalid($"missing property '{required}' in {name}");
			}
		}
	}

	private static string ReadString(JsonElement parent, string name)
	{
		JsonElement value = Require(parent, name);
		return value.ValueKind == JsonValueKind.String
			? value.GetString()!
			: throw Invalid($"'{name}' must be a string");
	}

	private static double? ReadNumber(JsonElement parent, string name)
	{
		JsonElement value = Require(parent, name);
		return value.ValueKind switch
		{
			JsonValueKind.Null => null,
			JsonValueKind.Number => value.GetDouble(),
			_ => throw Invalid($"'{name}' must be a number or null")
		};
	}

	private static T? ReadEnum<T>(JsonElement parent, string name, bool nullable) where T : struct, Enum
	{
		JsonElement value = Require(parent, name);

		if (value.ValueKind == JsonValueKind.Null)
		{
			return nullable ? null : throw Invalid($"'{name}' must not be null");
		}

		string text = value.ValueKind == JsonValueKind.String
			? value.GetString()!
			: throw Invalid($"'{name}' must be a string");

		// Exact, case-sensitive names only: numeric strings and other casings are rejected.
		return Enum.GetNames<T>().Contains(text, StringComparer.Ordinal)
			? Enum.Parse<T>(text)
			: throw Invalid($"unsupported value '{text}' for '{name}'");
	}

	private static AIServiceException Invalid(string reason, Exception? inner = null) =>
		new($"The AI service returned an invalid response: {reason}.", inner);
}
