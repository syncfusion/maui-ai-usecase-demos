using System.Text.Json;
using GeoServiceAvailability.Models;

namespace GeoServiceAvailability.Services;

/// <summary>A classification that passed every validation rule.</summary>
public sealed record RegionClassification(AvailabilityLevel Level, string Insight);

/// <summary>
/// Validates Azure OpenAI output before any of it reaches the UI. The model is never trusted:
/// unknown IDs, duplicates, missing regions, unsupported values and classifications that contradict the C# baseline are rejected.
/// </summary>
public static class AIResponseValidator
{
	private const int MaxInsightLength = 220;

	public static SearchIntentResult ParseIntent(string json)
	{
		using JsonDocument document = ParseObject(json, out JsonElement root);

		string status = GetString(root, "status") ?? string.Empty;
		switch (status)
		{
			case "Unsupported":
				return new SearchIntentResult(null, ServiceCatalog.SupportedCategoriesMessage);
			case "MultiCategory":
				return new SearchIntentResult(null, "Please ask about one service category at a time. " + ServiceCatalog.SupportedCategoriesMessage);
			case "UnsupportedSubtype":
				return new SearchIntentResult(null, "That facility type is not supported. Healthcare: Hospital, Clinic. Sports: Playground, Sports Complex, Recreation Center. Education: School, College. Public Transport: Bus Stop, Railway Station.");
			case "Supported":
				break;
			default:
				throw Invalid("The AI response did not contain a valid status.");
		}

		if (!TryParseExact(GetString(root, "category"), out ServiceCategory category))
		{
			throw Invalid("The AI response contained an unknown category.");
		}

		if (!TryParseExact(GetString(root, "analysisIntent"), out AnalysisIntent intent))
		{
			throw Invalid("The AI response contained an unknown analysis intent.");
		}

		string? subtype = GetString(root, "facilitySubtype");
		if (!string.IsNullOrWhiteSpace(subtype))
		{
			subtype = ServiceCatalog.NormalizeSubtype(category, subtype);
			if (subtype is null)
			{
				string supported = string.Join(", ", ServiceCatalog.GetSubtypes(category).Select(s => ServiceCatalog.GetFacilityLabel(category, s)));
				return new SearchIntentResult(null, $"That facility type is not available for {ServiceCatalog.GetDisplayName(category)}. Supported types: {supported}.");
			}
		}
		else
		{
			subtype = null;
		}

		return new SearchIntentResult(new SearchIntentModel(category, subtype, intent), null);
	}

	/// <summary>Returns exactly one validated classification per region, keyed by region ID, or throws <see cref="AIServiceException"/>.</summary>
	public static IReadOnlyDictionary<string, RegionClassification> ParseClassification(
		string json,
		ServiceCategory expectedCategory,
		IReadOnlyList<RegionAvailabilityModel> baseline)
	{
		using JsonDocument document = ParseObject(json, out JsonElement root);

		if (GetString(root, "category") is { } category && !string.Equals(category, expectedCategory.ToString(), StringComparison.Ordinal))
		{
			throw Invalid("The AI response was for a different category.");
		}

		if (!root.TryGetProperty("regions", out JsonElement regions) || regions.ValueKind != JsonValueKind.Array)
		{
			throw Invalid("The AI response did not contain a regions list.");
		}

		if (regions.GetArrayLength() != baseline.Count)
		{
			throw Invalid($"The AI response must contain exactly {baseline.Count} regions.");
		}

		Dictionary<string, RegionAvailabilityModel> known = baseline.ToDictionary(r => r.RegionId);
		var result = new Dictionary<string, RegionClassification>(baseline.Count);

		foreach (JsonElement item in regions.EnumerateArray())
		{
			string? id = item.ValueKind == JsonValueKind.Object ? GetString(item, "regionId") : null;
			if (id is null || !known.TryGetValue(id, out RegionAvailabilityModel? region))
			{
				throw Invalid("The AI response contained an unknown region.");
			}

			if (result.ContainsKey(id))
			{
				throw Invalid("The AI response contained a duplicate region.");
			}

			string? availability = GetString(item, "availability");
			if (availability is not ("High" or "Moderate" or "Low") || !Enum.TryParse(availability, out AvailabilityLevel level))
			{
				throw Invalid("The AI response contained an unsupported availability value.");
			}

			string insight = (GetString(item, "insight") ?? string.Empty).Trim();
			if (insight.Length == 0)
			{
				throw Invalid("The AI response was missing a regional insight.");
			}

			if (insight.Length > MaxInsightLength)
			{
				insight = insight[..(MaxInsightLength - 1)].TrimEnd() + "…";
			}

			// The AI adds context, but may not contradict the C# baseline by more than one step,
			// and a region without any matching facility can never be rated High.
			if (Math.Abs((int)level - (int)region.BaselineLevel) > 1 ||
				(region.FacilityCount == 0 && level == AvailabilityLevel.High))
			{
				throw Invalid("The AI classification contradicted the calculated metrics.");
			}

			result[id] = new RegionClassification(level, insight);
		}

		return result;
	}

	private static JsonDocument ParseObject(string json, out JsonElement root)
	{
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(json);
		}
		catch (JsonException ex)
		{
			throw new AIServiceException("The AI service returned a response that could not be read. Please try again.", ex);
		}

		root = document.RootElement;
		if (root.ValueKind != JsonValueKind.Object)
		{
			document.Dispose();
			throw Invalid("The AI response was not a JSON object.");
		}

		return document;
	}

	private static string? GetString(JsonElement element, string name) =>
		element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

	/// <summary>Accepts only the exact enum member names, never numbers.</summary>
	private static bool TryParseExact<T>(string? value, out T result) where T : struct, Enum
	{
		result = default;
		return value is not null && Enum.GetNames<T>().Contains(value) && Enum.TryParse(value, out result);
	}

	private static AIServiceException Invalid(string detail) =>
		new($"{detail} The map was left unchanged. Please try again.");
}
