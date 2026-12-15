namespace AIMapVisualization.Models;

/// <summary>Validated search instructions produced from a natural-language query.</summary>
public sealed class SearchIntentModel
{
	public LocationCategory Category { get; init; }

	public SearchFiltersModel Filters { get; init; } = new();

	public SortField SortBy { get; init; }

	public SortDirection SortOrder { get; init; }

	public SortField? SecondarySortBy { get; init; }

	public VisualizationType Visualization { get; init; }
}

/// <summary>
/// The supported/unsupported envelope returned by the AI service.
/// Exactly one of <see cref="Intent"/> (supported) or <see cref="Message"/> (unsupported) is set.
/// </summary>
public sealed class SearchIntentResult
{
	public bool IsSupported => Intent is not null;

	public SearchIntentModel? Intent { get; private init; }

	public string? Message { get; private init; }

	public static SearchIntentResult Supported(SearchIntentModel intent) => new() { Intent = intent };

	public static SearchIntentResult Unsupported(string message) => new() { Message = message };
}
