using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Syncfusion.Maui.Maps;
using AIMapVisualization.Models;
using AIMapVisualization.Services;

namespace AIMapVisualization.ViewModels;

public sealed record SuggestionChip(string Label, string Query);

public partial class MainViewModel : ObservableObject
{
	private const double ViewportPaddingFactor = 0.15;
	private const double MinimumViewportSpanDegrees = 0.03;

	private readonly IAIIntentService _aiService;
	private readonly LocationDataService _dataService;
	private readonly LocationSearchService _searchService;
	private readonly MarkerVisualizationService _visualizationService;

	private IReadOnlyList<LocationModel> _locations = [];
	private bool _isInitialized;

	public MainViewModel(
		IAIIntentService aiService,
		LocationDataService dataService,
		LocationSearchService searchService,
		MarkerVisualizationService visualizationService)
	{
		_aiService = aiService;
		_dataService = dataService;
		_searchService = searchService;
		_visualizationService = visualizationService;
	}

	public IReadOnlyList<SuggestionChip> SuggestedQueries { get; } =
	[
		new("Best Restaurants", "Find the best restaurants nearby"),
		new("Nearest Petrol Bunk", "Find the nearest petrol bunk"),
		new("Top-Rated Hotels", "Show top-rated hotels")
	];

	/// <summary>Raised when a map tap selects a result so the list can scroll to it.</summary>
	public event Action<LocationResultModel>? ScrollToResultRequested;

	[ObservableProperty]
	private string _searchText = string.Empty;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SearchCommand))]
	[NotifyCanExecuteChangedFor(nameof(SearchSuggestionCommand))]
	private bool _isBusy;

	[ObservableProperty]
	private string _aiStatusText = "AI Checking";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasStatus))]
	private string _statusMessage = string.Empty;

	[ObservableProperty]
	private bool _isStatusError;

	[ObservableProperty]
	private string _resultsTitle = "All Places";

	[ObservableProperty]
	private string _resultsSubtitle = string.Empty;

	[ObservableProperty]
	private string _sortedByText = "Sorted by distance";

	[ObservableProperty]
	private string _legendTitle = "ALL PLACES";

	[ObservableProperty]
	private IReadOnlyList<LegendItemModel> _legendItems = [];

	[ObservableProperty]
	private IReadOnlyList<LocationResultModel> _results = [];

	[ObservableProperty]
	private MapMarkerCollection _markers = new();

	[ObservableProperty]
	private MapLatLngBounds? _viewport;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasSelection))]
	[NotifyPropertyChangedFor(nameof(SelectedLocationId))]
	private LocationResultModel? _selectedResult;

	public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

	public bool HasSelection => SelectedResult is not null;

	/// <summary>The single source of truth for selection. Map markers and result cards both follow it.</summary>
	public string? SelectedLocationId => SelectedResult?.Id;

	[RelayCommand]
	private async Task InitializeAsync()
	{
		if (_isInitialized)
		{
			return;
		}

		_isInitialized = true;

		try
		{
			_locations = await _dataService.GetLocationsAsync();
		}
		catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException)
		{
			SetStatus("The demo location data could not be loaded.", isError: true);
			AiStatusText = "Data Error";
			return;
		}

		ApplyResults(
			"All Places",
			"Sorted by distance",
			_searchService.GetAll(_locations),
			visualization: null,
			noMatchMessage: null);

		string? configurationError = await _aiService.GetConfigurationErrorAsync();
		AiStatusText = configurationError is null ? "AI Enabled" : "AI Not Configured";
		if (configurationError is not null)
		{
			SetStatus(configurationError, isError: true);
		}
	}

	[RelayCommand(CanExecute = nameof(CanSearch))]
	private Task SearchAsync() => RunSearchAsync(SearchText);

	[RelayCommand(CanExecute = nameof(CanSearch))]
	private Task SearchSuggestionAsync(SuggestionChip? chip)
	{
		if (chip is null)
		{
			return Task.CompletedTask;
		}

		SearchText = chip.Query;
		return RunSearchAsync(chip.Query);
	}

	[RelayCommand]
	private void SelectMarker(object? marker)
	{
		if (marker is not MapMarkerModel model)
		{
			return;
		}

		SelectLocation(model.LocationId);
		if (SelectedResult is { } result)
		{
			ScrollToResultRequested?.Invoke(result);
		}
	}

	[RelayCommand]
	private void ClearSelection() => SelectLocation(null);

	[RelayCommand]
	private void FitToResults() => Viewport = ComputeViewport(Markers);

	partial void OnSelectedResultChanged(LocationResultModel? value)
	{
		string? id = value?.Id;
		foreach (MapMarker marker in Markers)
		{
			if (marker is MapMarkerModel model)
			{
				model.IsSelected = model.LocationId == id;
			}
		}
	}

	private CancellationTokenSource? _searchCts;

	private bool CanSearch() => !IsBusy;

	private void SelectLocation(string? id)
	{
		SelectedResult = id is null ? null : Results.FirstOrDefault(r => r.Id == id);
	}

	private async Task RunSearchAsync(string query)
	{
		query = query.Trim();
		if (query.Length == 0)
		{
			SetStatus("Enter what you are looking for, for example \"best restaurants nearby\".", isError: true);
			return;
		}

		IsBusy = true;
		SetStatus(string.Empty, isError: false);
		_searchCts = new CancellationTokenSource();

		try
		{
			SearchIntentResult result = await _aiService.InterpretAsync(query, _searchCts.Token);

			if (result.Intent is not { } intent)
			{
				SetStatus(result.Message ?? "This sample supports restaurants, petrol stations, and hotels.", isError: false);
				return;
			}

			IReadOnlyList<SearchMatch> matches = _searchService.Search(_locations, intent);
			ApplyResults(
				BuildTitle(intent),
				BuildSortedBy(intent),
				matches,
				intent.Visualization,
				noMatchMessage: "No places match that search. Try relaxing a filter.");
		}
		catch (AIServiceException ex)
		{
			SetStatus(ex.Message, isError: true);
		}
		catch (OperationCanceledException)
		{
			SetStatus("The search was cancelled.", isError: false);
		}
		finally
		{
			_searchCts.Dispose();
			_searchCts = null;
			IsBusy = false;
		}
	}

	[RelayCommand]
	private void CancelSearch() => _searchCts?.Cancel();

	/// <summary>Builds the list, markers, legend and viewport from one match list so they can never disagree.</summary>
	private void ApplyResults(
		string title,
		string sortedBy,
		IReadOnlyList<SearchMatch> matches,
		VisualizationType? visualization,
		string? noMatchMessage)
	{
		SelectedResult = null;

		var results = new List<LocationResultModel>(matches.Count);
		var markers = new MapMarkerCollection();

		for (int i = 0; i < matches.Count; i++)
		{
			LocationModel location = matches[i].Location;
			MarkerStyle style = visualization is { } v
				? _visualizationService.Classify(location, matches[i].DistanceKm, v)
				: MarkerVisualizationService.Neutral;

			results.Add(new LocationResultModel
			{
				Location = location,
				Rank = i + 1,
				DistanceKm = matches[i].DistanceKm,
				Style = style
			});

			markers.Add(new MapMarkerModel
			{
				LocationId = location.Id,
				Name = location.Name,
				Latitude = location.Latitude,
				Longitude = location.Longitude,
				Glyph = GetGlyph(location.Category),
				Code = style.Code,
				FillColor = style.FillHex,
				TextColor = style.TextHex
			});
		}

		if (visualization is { } viz)
		{
			(LegendTitle, LegendItems) = _visualizationService.BuildLegend(viz);
		}
		else
		{
			LegendTitle = "ALL PLACES";
			LegendItems =
			[
				new("Restaurant", GetGlyph(LocationCategory.Restaurant), MarkerVisualizationService.Neutral.FillHex),
				new("Petrol Station", GetGlyph(LocationCategory.PetrolStation), MarkerVisualizationService.Neutral.FillHex),
				new("Hotel", GetGlyph(LocationCategory.Hotel), MarkerVisualizationService.Neutral.FillHex)
			];
		}

		ResultsTitle = title;
		ResultsSubtitle = matches.Count == 1 ? "1 matching place" : $"{matches.Count} matching places";
		SortedByText = sortedBy;
		Results = results;
		Markers = markers;

		if (matches.Count > 0)
		{
			Viewport = ComputeViewport(markers);
		}

		if (matches.Count == 0 && noMatchMessage is not null)
		{
			SetStatus(noMatchMessage, isError: false);
		}
	}

	private static MapLatLngBounds ComputeViewport(MapMarkerCollection markers)
	{
		var points = markers.OfType<MapMarkerModel>().ToList();
		if (points.Count == 0)
		{
			points.Add(new MapMarkerModel { Latitude = LocationSearchService.ReferenceLatitude, Longitude = LocationSearchService.ReferenceLongitude });
		}

		double minLat = points.Min(p => p.Latitude);
		double maxLat = points.Max(p => p.Latitude);
		double minLon = points.Min(p => p.Longitude);
		double maxLon = points.Max(p => p.Longitude);

		double latPad = Math.Max((maxLat - minLat) * ViewportPaddingFactor, MinimumViewportSpanDegrees / 2);
		double lonPad = Math.Max((maxLon - minLon) * ViewportPaddingFactor, MinimumViewportSpanDegrees / 2);

		return new MapLatLngBounds
		{
			Southwest = new MapLatLng(minLat - latPad, minLon - lonPad),
			Northeast = new MapLatLng(maxLat + latPad, maxLon + lonPad)
		};
	}

	private void SetStatus(string message, bool isError)
	{
		StatusMessage = message;
		IsStatusError = isError;
	}

	private static string GetGlyph(LocationCategory category) => category switch
	{
		LocationCategory.Restaurant => "\U0001F374",
		LocationCategory.PetrolStation => "\u26FD",
		_ => "\U0001F3E8"
	};

	private static string BuildTitle(SearchIntentModel intent)
	{
		SearchFiltersModel filters = intent.Filters;
		var words = new List<string>();

		if (intent.SortBy == SortField.Distance && intent.SortOrder == SortDirection.Ascending)
		{
			words.Add("Nearest");
		}
		else if (intent.SortBy == SortField.Rating && intent.SortOrder == SortDirection.Descending && filters.PricePreference is null)
		{
			words.Add("Top-Rated");
		}

		if (filters.PricePreference is { } price)
		{
			words.Add(price.ToString());
		}

		if (filters.FoodType is { } food)
		{
			words.Add(food == FoodType.Vegetarian ? "Vegetarian" : "Non-Vegetarian");
		}

		words.Add(intent.Category switch
		{
			LocationCategory.Restaurant => "Restaurants",
			LocationCategory.PetrolStation => "Petrol Stations",
			_ => "Hotels"
		});

		if (filters.MinimumRatingExclusive is { } rating)
		{
			words.Add($"Above {rating:0.#} Stars");
		}

		if (filters.MaximumDistanceKm is { } distance)
		{
			words.Add($"Within {distance:0.#} km");
		}

		return string.Join(' ', words);
	}

	private static string BuildSortedBy(SearchIntentModel intent)
	{
		static string Name(SortField field) => field.ToString().ToLowerInvariant();

		string text = $"Sorted by {Name(intent.SortBy)}";
		return intent.SecondarySortBy is { } secondary ? $"{text}, then {Name(secondary)}" : text;
	}
}
