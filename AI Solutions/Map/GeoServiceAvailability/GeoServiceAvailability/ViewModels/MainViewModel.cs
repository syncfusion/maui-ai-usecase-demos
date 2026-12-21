using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Syncfusion.Maui.Maps;
using GeoServiceAvailability.Models;
using GeoServiceAvailability.Services;

namespace GeoServiceAvailability.ViewModels;

public sealed partial class SuggestionChip(string label, string query, ServiceCategory category) : ObservableObject
{
	public string Label { get; } = label;
	public string Query { get; } = query;
	public ServiceCategory Category { get; } = category;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(BackgroundColor), nameof(TextColor), nameof(BorderColor))]
	private bool _isActive;

	// Bound directly, so only the active chip is highlighted and an inactive one always returns to the default look.
	public Color BackgroundColor => IsActive ? Color.FromArgb("#4F46E5") : Colors.White;
	public Color TextColor => IsActive ? Colors.White : Color.FromArgb("#0F172A");
	public Color BorderColor => IsActive ? Color.FromArgb("#4F46E5") : Color.FromArgb("#E2E8F0");
}

public partial class MainViewModel : ObservableObject
{
	private readonly IAIAvailabilityService _aiService;
	private readonly LocationDataService _dataService;
	private readonly AvailabilityAnalysisService _analysisService;
	private readonly MapVisualizationService _visualizationService;

	private GeographicData? _data;
	private string _lastQuery = string.Empty;
	private int _searchVersion;
	private CancellationTokenSource? _searchCts;

	public MainViewModel(
		IAIAvailabilityService aiService,
		LocationDataService dataService,
		AvailabilityAnalysisService analysisService,
		MapVisualizationService visualizationService)
	{
		_aiService = aiService;
		_dataService = dataService;
		_analysisService = analysisService;
		_visualizationService = visualizationService;

		SuggestedSearches =
		[
			new("Healthcare", "Show healthcare availability across Chennai.", ServiceCategory.Healthcare),
			new("Sports", "Show sports facility availability.", ServiceCategory.Sports),
			new("Education", "Show education availability.", ServiceCategory.Education),
			new("Public Transport", "Show public transport accessibility.", ServiceCategory.PublicTransport)
		];
	}

	public IReadOnlyList<SuggestionChip> SuggestedSearches { get; }

	[ObservableProperty]
	private string _searchText = string.Empty;

	[ObservableProperty]
	private bool _isBusy;

	/// <summary>Loaded once. The shape layer keeps this source for every search, so boundaries are never recreated.</summary>
	[ObservableProperty]
	private MapSource? _shapesSource;

	/// <summary>One collection for the life of the app. It is updated in place so the shape layer re-applies the fills on every change.</summary>
	public ObservableCollection<MapRegionItem> MapData { get; } = [];

	private void SetMapData(IEnumerable<MapRegionItem> items)
	{
		MapData.Clear();
		foreach (MapRegionItem item in items)
		{
			MapData.Add(item);
		}

		OnPropertyChanged(nameof(MapData));
	}

	/// <summary>Facilities of the searched category (and subtype), shown as markers on the map.</summary>
	[ObservableProperty]
	private IReadOnlyList<FacilityModel> _mapFacilities = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasStatus))]
	private string _statusMessage = string.Empty;

	[ObservableProperty]
	private bool _isStatusError;

	[ObservableProperty]
	private bool _canRetry;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsLegendVisible))]
	private string _legendTitle = string.Empty;

	[ObservableProperty]
	private IReadOnlyList<LegendItemModel> _legendItems = [];

	[ObservableProperty]
	private string _resultsTitle = string.Empty;

	[ObservableProperty]
	private string _summaryText = string.Empty;

	[ObservableProperty]
	private int _highCount;

	[ObservableProperty]
	private int _moderateCount;

	[ObservableProperty]
	private int _lowCount;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowResultsPanel))]
	[NotifyPropertyChangedFor(nameof(ShowEmptyHint))]
	[NotifyPropertyChangedFor(nameof(ShowSummary))]
	[NotifyPropertyChangedFor(nameof(ShowInsightsToggle))]
	[NotifyPropertyChangedFor(nameof(ShowRegionList))]
	[NotifyPropertyChangedFor(nameof(ShowCompactRegion))]
	private bool _hasResults;

	[ObservableProperty]
	private IReadOnlyList<RegionAvailabilityModel> _regions = [];

	/// <summary>The one selected region ID. The map selection, the insight cards and the metrics panel all follow it.</summary>
	[ObservableProperty]
	private string? _selectedRegionId;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowCompactRegion))]
	private RegionAvailabilityModel? _selectedRegion;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowRegionList))]
	[NotifyPropertyChangedFor(nameof(ShowCompactRegion))]
	[NotifyPropertyChangedFor(nameof(ShowResultsPanel))]
	[NotifyPropertyChangedFor(nameof(ShowEmptyHint))]
	[NotifyPropertyChangedFor(nameof(IsNarrow))]
	[NotifyPropertyChangedFor(nameof(ShowSummary))]
	private bool _isWide;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ShowRegionList))]
	[NotifyPropertyChangedFor(nameof(ShowCompactRegion))]
	private bool _isInsightsExpanded;

	public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);
	public bool IsLegendVisible => !string.IsNullOrEmpty(LegendTitle);
	public bool ShowResultsPanel => HasResults || IsWide;
	public bool ShowEmptyHint => IsWide && !HasResults;
	public bool IsNarrow => !IsWide;
	public bool ShowSummary => IsWide && HasResults;
	public bool ShowInsightsToggle => IsNarrow && HasResults;
	public bool ShowRegionList => HasResults && (IsWide || IsInsightsExpanded);
	public bool ShowCompactRegion => HasResults && !IsWide && !IsInsightsExpanded && SelectedRegion is not null;

	/// <summary>Loads the GeoJSON and JSON data and shows all eight regions in neutral gray.</summary>
	[RelayCommand]
	private async Task InitializeAsync()
	{
		if (_data is not null)
		{
			return;
		}

		IsBusy = true;
		try
		{
			_data = await _dataService.LoadAsync();
			SetMapData(_visualizationService.BuildNeutralItems(_data.Regions));
			ShapesSource = MapSource.FromStream(new MemoryStream(_data.GeoJson));
			SetStatus(string.Empty, isError: false);
		}
		catch (GeographicDataException ex)
		{
			SetStatus(ex.Message, isError: true, canRetry: true);
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	private Task SearchAsync() => RunSearchAsync(SearchText);

	[RelayCommand]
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
	private async Task RetryAsync()
	{
		if (_data is null)
		{
			await InitializeAsync();
		}
		else if (_lastQuery.Length > 0)
		{
			await RunSearchAsync(_lastQuery);
		}
	}

	[RelayCommand]
	private void SelectRegion(string? regionId) => SelectedRegionId = regionId;

	[RelayCommand]
	private void ToggleInsights() => IsInsightsExpanded = !IsInsightsExpanded;

	partial void OnSelectedRegionIdChanged(string? value) => UpdateSelectedRegion();

	partial void OnRegionsChanged(IReadOnlyList<RegionAvailabilityModel> value) => UpdateSelectedRegion();

	private void UpdateSelectedRegion()
	{
		foreach (RegionAvailabilityModel region in Regions)
		{
			region.IsSelected = region.RegionId == SelectedRegionId;
		}

		SelectedRegion = SelectedRegionId is null ? null : Regions.FirstOrDefault(r => r.RegionId == SelectedRegionId);
	}

	private async Task RunSearchAsync(string query)
	{
		query = query.Trim();
		if (query.Length == 0)
		{
			SetStatus("Enter a question to search, for example \"Show healthcare availability across Chennai.\"", isError: true);
			return;
		}

		if (_data is null)
		{
			SetStatus("The geographic data is not loaded yet.", isError: true, canRetry: true);
			return;
		}

		// A newer search supersedes any request still in flight; its late results are ignored.
		_searchCts?.Cancel();
		_searchCts = new CancellationTokenSource();
		CancellationToken token = _searchCts.Token;
		int version = ++_searchVersion;

		_lastQuery = query;
		IsBusy = true;
		SetStatus(string.Empty, isError: false);

		try
		{
			if (_aiService.GetConfigurationError() is { } configurationError)
			{
				SetStatus(configurationError, isError: true, canRetry: true);
				return;
			}

			SearchIntentResult interpreted = await _aiService.InterpretQueryAsync(query, token);
			if (version != _searchVersion)
			{
				return;
			}

			if (interpreted.Intent is not { } intent)
			{
				SetStatus(interpreted.Message ?? ServiceCatalog.SupportedCategoriesMessage, isError: true);
				return;
			}

			AvailabilityAnalysisResult analysis = _analysisService.Analyze(_data.Regions, _data.Facilities, intent.Category, intent.FacilitySubtype);
			if (!analysis.HasData)
			{
				ApplyNoData(intent);
				return;
			}

			IReadOnlyDictionary<string, RegionClassification> classifications =
				await _aiService.ClassifyRegionsAsync(intent, analysis, token);
			if (version != _searchVersion)
			{
				return;
			}

			ApplyResults(intent, analysis, classifications);
		}
		catch (OperationCanceledException)
		{
			// Superseded by a newer search.
		}
		catch (AIServiceException ex)
		{
			if (version == _searchVersion)
			{
				// The existing map and results are deliberately left untouched so the user can retry.
				SetStatus(ex.Message, isError: true, canRetry: true);
			}
		}
		finally
		{
			if (version == _searchVersion)
			{
				IsBusy = false;
			}
		}
	}

	private void ApplyResults(
		SearchIntentModel intent,
		AvailabilityAnalysisResult analysis,
		IReadOnlyDictionary<string, RegionClassification> classifications)
	{
		foreach (RegionAvailabilityModel region in analysis.Regions)
		{
			RegionClassification classification = classifications[region.RegionId];
			region.Level = classification.Level;
			region.Insight = classification.Insight;
		}

		// Priority order: weakest regions first when the user asked about low availability, strongest first otherwise.
		IEnumerable<RegionAvailabilityModel> ordered = intent.AnalysisIntent == AnalysisIntent.LowAvailability
			? analysis.Regions.OrderBy(r => r.Level).ThenBy(r => r.BaselineScore)
			: analysis.Regions.OrderByDescending(r => r.Level).ThenByDescending(r => r.BaselineScore);
		List<RegionAvailabilityModel> sorted = ordered.ToList();

		(string title, IReadOnlyList<LegendItemModel> items) = _visualizationService.BuildLegend(intent.Category);

		string label = ServiceCatalog.GetFacilityLabel(intent.Category, intent.FacilitySubtype).ToLowerInvariant();
		ResultsTitle = title;
		SummaryText = $"Regional {label} availability based on facility distribution, population, and proximity.";
		HighCount = sorted.Count(r => r.Level == AvailabilityLevel.High);
		ModerateCount = sorted.Count(r => r.Level == AvailabilityLevel.Moderate);
		LowCount = sorted.Count(r => r.Level == AvailabilityLevel.Low);

		LegendTitle = title;
		LegendItems = items;
		Regions = sorted;
		HasResults = true;
		MapFacilities = _data!.Facilities
			.Where(f => f.Category == intent.Category &&
				(intent.FacilitySubtype is null || string.Equals(f.Subtype, intent.FacilitySubtype, StringComparison.OrdinalIgnoreCase)))
			.ToList();

		// The same shape layer is reused: only the data items, and with them the fill colors, change.
		SetMapData(_visualizationService.BuildItems(sorted));
		// Every new result starts with its top-priority region selected, so the map, cards and metrics agree.
		SelectedRegionId = sorted[0].RegionId;
		SetActiveChip(intent.Category);
		SetStatus(string.Empty, isError: false);
	}

	private void ApplyNoData(SearchIntentModel intent)
	{
		Regions = [];
		HasResults = false;
		MapFacilities = [];
		LegendTitle = string.Empty;
		ResultsTitle = string.Empty;
		SetMapData(_visualizationService.BuildNeutralItems(_data!.Regions));
		SetActiveChip(intent.Category);

		string label = ServiceCatalog.GetFacilityLabel(intent.Category, intent.FacilitySubtype).ToLowerInvariant();
		SetStatus($"No {label} facilities exist in the demonstration dataset, so no availability can be shown.", isError: false);
	}

	private void SetActiveChip(ServiceCategory category)
	{
		foreach (SuggestionChip chip in SuggestedSearches)
		{
			chip.IsActive = chip.Category == category;
		}
	}

	private void SetStatus(string message, bool isError, bool canRetry = false)
	{
		StatusMessage = message;
		IsStatusError = isError;
		CanRetry = canRetry && message.Length > 0;
	}
}
