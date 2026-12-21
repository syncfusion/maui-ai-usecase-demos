using System.ComponentModel;
using Syncfusion.Maui.Maps;
using GeoServiceAvailability.Models;
using GeoServiceAvailability.ViewModels;

namespace GeoServiceAvailability.Views;

public partial class MainPage : ContentPage
{
	private const double WideBreakpoint = 900;
	private const double CollapsedListHeight = 280;

	private readonly MainViewModel _viewModel;
	private bool _initialized;
	private bool _layoutApplied;
	private bool _isWide;
	private bool _syncingSelection;

	public MainPage(MainViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_viewModel.PropertyChanged += OnViewModelPropertyChanged;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (_initialized)
		{
			return;
		}

		_initialized = true;
		await _viewModel.InitializeCommand.ExecuteAsync(null);
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);

		if (width <= 0)
		{
			return;
		}

		bool wide = width >= WideBreakpoint;
		if (!_layoutApplied || wide != _isWide)
		{
			ApplyLayout(wide);
		}
	}

	/// <summary>Desktop: 35% panel on the left and the map filling the other 65%. Mobile: map-focused, with the insights panel at the bottom.</summary>
	private void ApplyLayout(bool wide)
	{
		_layoutApplied = true;
		_isWide = wide;
		_viewModel.IsWide = wide;

		if (wide)
		{
			Body.ColumnDefinitions = new ColumnDefinitionCollection(
				new ColumnDefinition(new GridLength(35, GridUnitType.Star)),
				new ColumnDefinition(new GridLength(65, GridUnitType.Star)));
			Body.RowDefinitions = new RowDefinitionCollection(
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Star));

			Place(SearchSection, row: 0, column: 0, rowSpan: 1);
			Place(ResultsSection, row: 1, column: 0, rowSpan: 1);
			Place(MapSection, row: 0, column: 1, rowSpan: 2);
			RegionList.HeightRequest = -1;
			MapSection.Margin = new Thickness(12);
		}
		else
		{
			Body.ColumnDefinitions = new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star));
			Body.RowDefinitions = new RowDefinitionCollection(
				new RowDefinition(GridLength.Auto),
				new RowDefinition(GridLength.Star),
				new RowDefinition(GridLength.Auto));

			Place(SearchSection, row: 0, column: 0, rowSpan: 1);
			Place(MapSection, row: 1, column: 0, rowSpan: 1);
			Place(ResultsSection, row: 2, column: 0, rowSpan: 1);
			RegionList.HeightRequest = CollapsedListHeight;
			MapSection.Margin = new Thickness(8);
		}
	}

	private static void Place(BindableObject element, int row, int column, int rowSpan)
	{
		Grid.SetRow(element, row);
		Grid.SetColumn(element, column);
		Grid.SetRowSpan(element, rowSpan);
	}

	/// <summary>A tap on a shape selects that region. Selecting the selected shape again clears the selection.</summary>
	private void OnShapeSelected(object? sender, ShapeSelectedEventArgs e)
	{
		if (_syncingSelection || e.DataItem is not MapRegionItem item)
		{
			return;
		}

		if (e.IsSelected)
		{
			_viewModel.SelectRegionCommand.Execute(item.RegionId);
		}
		else if (_viewModel.SelectedRegionId == item.RegionId)
		{
			_viewModel.SelectRegionCommand.Execute(null);
		}
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(MainViewModel.MapData) or nameof(MainViewModel.SelectedRegionId))
		{
			// Deferred so the shape layer has already received and laid out the new data items.
			Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), SyncMapSelection);
		}

		if (e.PropertyName == nameof(MainViewModel.MapFacilities))
		{
			UpdateFacilityMarkers();
		}

		if (e.PropertyName == nameof(MainViewModel.SelectedRegionId))
		{
			// Deferred so the list has finished binding the new cards; scrolling to an item the native list does not have yet crashes.
			Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), ScrollToSelectedRegion);
		}
	}

	/// <summary>Keeps the shape layer's selection equal to the view model's single selected region ID.</summary>
	private void SyncMapSelection()
	{
		MapRegionItem? item = _viewModel.MapData.FirstOrDefault(i => i.RegionId == _viewModel.SelectedRegionId);

		_syncingSelection = true;
		try
		{
			if (ShapeLayer.DataSource is null)
			{
				return;
			}

			var selected = ShapeLayer.SelectedItems;
			if (item is null)
			{
				if (selected.Count > 0)
				{
					selected.Clear();
				}
			}
			else if (selected.Count != 1 || !ReferenceEquals(selected[0], item))
			{
				selected.Clear();
				selected.Add(item);
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Map selection sync failed: {ex}");
		}
		finally
		{
			_syncingSelection = false;
		}
	}

	private static readonly Dictionary<string, Color> MarkerColors = new()
	{
		["Hospital"] = Color.FromArgb("#DC2626"),
		["Clinic"] = Color.FromArgb("#F97316"),
		["Playground"] = Color.FromArgb("#16A34A"),
		["SportsComplex"] = Color.FromArgb("#0D9488"),
		["RecreationCenter"] = Color.FromArgb("#65A30D"),
		["School"] = Color.FromArgb("#2563EB"),
		["College"] = Color.FromArgb("#7C3AED"),
		["BusStop"] = Color.FromArgb("#D97706"),
		["RailwayStation"] = Color.FromArgb("#DB2777")
	};

	/// <summary>Replaces the markers on the shape layer with one marker per facility of the current search.</summary>
	private void UpdateFacilityMarkers()
	{
		// Markers is an IEnumerable<MapMarker> property, so a new collection is assigned instead of editing it in place.
		ShapeLayer.Markers = _viewModel.MapFacilities
			.Select(facility => new MapMarker
			{
				Latitude = facility.Latitude,
				Longitude = facility.Longitude,
				IconType = MapIconType.Circle,
				IconFill = MarkerColors.GetValueOrDefault(facility.Subtype, Colors.Gray),
				IconStroke = Colors.White,
				IconWidth = 14,
				IconHeight = 14
			})
			.ToList();
	}

	private void ScrollToSelectedRegion()
	{
		if (_viewModel.ShowRegionList && _viewModel.SelectedRegion is { } region && _viewModel.Regions.Contains(region))
		{
			try
			{
				RegionList.ScrollTo(region, position: ScrollToPosition.MakeVisible, animate: false);
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"ScrollTo failed: {ex}");
			}
		}
	}

	private void OnZoomInClicked(object? sender, EventArgs e) =>
		ZoomPan.ZoomLevel = Math.Min(ZoomPan.MaxZoomLevel, ZoomPan.ZoomLevel + 1);

	private void OnZoomOutClicked(object? sender, EventArgs e) =>
		ZoomPan.ZoomLevel = Math.Max(ZoomPan.MinZoomLevel, ZoomPan.ZoomLevel - 1);

	private void OnZoomResetClicked(object? sender, EventArgs e) =>
		ZoomPan.ZoomLevel = ZoomPan.MinZoomLevel;
}
