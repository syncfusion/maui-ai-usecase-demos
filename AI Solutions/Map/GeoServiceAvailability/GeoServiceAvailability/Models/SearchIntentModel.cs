namespace GeoServiceAvailability.Models;

/// <summary>The validated criteria Azure OpenAI extracted from the user's query.</summary>
public sealed record SearchIntentModel(ServiceCategory Category, string? FacilitySubtype, AnalysisIntent AnalysisIntent);

/// <summary>Either a validated intent, or a user-facing message explaining why the query was rejected.</summary>
public sealed record SearchIntentResult(SearchIntentModel? Intent, string? Message);
