using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices.Sensors;
using Syncfusion.Maui.AIAssistView;
using Syncfusion.Maui.Calendar;
using Syncfusion.Maui.Maps;
using Syncfusion.Maui.Toolkit.BottomSheet;
using Syncfusion.Maui.Toolkit.Chips;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using TravelPlanner.Models;
using TravelPlanner.ViewModels;

namespace TravelPlanner;

public partial class MainPage : ContentPage
{
    private readonly TravelPlannerViewModel _vm;
    private readonly IKeyboardService? _keyboardService;

    private bool _isDesktop = DeviceInfo.Idiom == DeviceIdiom.Desktop || DeviceInfo.Idiom == DeviceIdiom.Tablet;

    // Tracks whether we've disabled the custom composer after the first send
    private bool _composerDisabledAfterFirstSend;

    // Helpers to resolve device-specific elements (Phone vs Desktop)
    private SfCalendar? TripCalendarControl => _isDesktop ? TripCalendarDesktop : TripCalendar;

    // Helpers to resolve active MapTileLayer for the main map
    private MapTileLayer? ActiveMainTileLayer => _isDesktop ? MainMapDesktopLayer : MainMapLayer;

    private static string GetMarkerLabelText(object? source, string fallback, string? description = null, string? category = null)
    {
        if (source is MapMarkerLabel label)
        {
            if (!string.IsNullOrWhiteSpace(label.DisplayName))
                return label.DisplayName;
            if (!string.IsNullOrWhiteSpace(label.Name))
                return label.Name;
        }

        if (source is string s && !string.IsNullOrWhiteSpace(s))
            return s;

        var fromModel = MapMarkerLabel.From(source, fallback, description, category);
        return !string.IsNullOrWhiteSpace(fromModel.DisplayName) ? fromModel.DisplayName : fallback;
    }

    private MapMarkerLabel BuildMarkerLabel(object? source, string fallback, string? description = null, string? category = null)
    {
        var label = new MapMarkerLabel
        {
            Name = GetMarkerLabelText(source, fallback, description, category),
            Description = description ?? string.Empty,
            Category = category ?? fallback
        };

        if (source is not null)
        {
            var nameProp = source.GetType().GetProperty("Name");
            if (nameProp?.GetValue(source) is string name && !string.IsNullOrWhiteSpace(name))
                label.Name = name;

            var categoryProp = source.GetType().GetProperty("Category");
            if (categoryProp?.GetValue(source) is string cat && !string.IsNullOrWhiteSpace(cat))
                label.Category = cat;

            var addressProp = source.GetType().GetProperty("Address");
            if (addressProp?.GetValue(source) is string addr && !string.IsNullOrWhiteSpace(addr))
                label.Description = addr;
        }

        return label;
    }

    // Track the pin pinned for the device current location
    private MapMarker? _currentLocationMarker;
    private int _dayMapVersion;
    private MapPolylineLayer? _dayRouteLayer;

    public ICommand AssistRequestCommand { get; }

    // Parameterless constructor to support XAML instantiation (Shell DataTemplates)
    public MainPage() : this(ResolveViewModel()) { }

    private static TravelPlannerViewModel ResolveViewModel()
    {
        var services = Application.Current?.Handler?.MauiContext?.Services;
        if (services == null)
            throw new InvalidOperationException("Service provider is not available.");
        var vm = services.GetService<TravelPlannerViewModel>();
        if (vm == null)
            throw new InvalidOperationException("TravelPlannerViewModel is not registered.");
        return vm;
    }

    public MainPage(TravelPlannerViewModel vm)
    {
        // Initialize command BEFORE InitializeComponent so XAML binding has a valid command instance
        AssistRequestCommand = new Command<object>(async param => await ExecuteAssistRequestAsync(param));

        // Set BindingContext BEFORE InitializeComponent so bindings resolve during XAML load
        _vm = vm;
        BindingContext = _vm;

        InitializeComponent();

        // The itinerary drawer is created in XAML; it needs the same view model for its bindings.
        ItineraryPane.BindingContext = _vm;
        ItineraryPaneDesktop.BindingContext = _vm;

#if ANDROID
        if (Platform.CurrentActivity != null)
        {
            _keyboardService = new KeyboardService_Android(Platform.CurrentActivity);
            _keyboardService.KeyboardVisibilityChanged += OnKeyboardVisibilityChanged;
        }
#elif IOS
        _keyboardService = new KeyboardService_iOS();
        _keyboardService.KeyboardVisibilityChanged += OnKeyboardVisibilityChanged;
#endif
        // React to Destination changes to update the main map
        _vm.PropertyChanged += Vm_PropertyChanged;

        // When the ViewModel resets trip state, clear view-only state (calendar selection,
        // map pins, interests picker selection).
        _vm.TripRestarted += OnVmTripRestarted;

        // Tapping a place in the day plan zooms the map to it.
        _vm.PlaceSelected += OnPlaceSelected;

        // On phones the itinerary panel takes the lower half of the screen; the map keeps the rest.
        SizeChanged += (_, _) => UpdateItineraryPaneHeight();

        this.Loaded += async (_, __) =>
        {
            try
            {
                // On desktop, start the conversation immediately in the desktop panel
                if (_isDesktop)
                {
                    TryStartConversation();
                }
                // Try to obtain and show device current location on the main map
                try { await TryShowCurrentLocationAsync(); } catch { }
            }
            catch { }
        };

        // Animate floating button subtly using Dispatcher timer
        this.Dispatcher.StartTimer(TimeSpan.FromSeconds(2), () =>
        {
            if (AiButton != null)
            {
                _ = AiButton.ScaleToAsync(1.05, 250, Easing.CubicInOut)
                    .ContinueWith(_ => AiButton.ScaleToAsync(1.00, 250, Easing.CubicInOut));
            }
            return true;
        });

        // Ensure the conversation starts early
        TryStartConversation();
    }


    // On phones the itinerary panel takes the lower half of the screen; the map keeps the rest.
    private void UpdateItineraryPaneHeight()
    {
        if (Height <= 0 || _isDesktop)
            return;
        ItineraryPane.HeightRequest = Height * 0.5;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Enforce future-only dates (no today)
        try
        {
            if (TripCalendarControl != null)
                TripCalendarControl.MinimumDate = DateTime.Today.AddDays(1);
        }
        catch { }

        // Fallback: start the conversation if it hasn't yet
        TryStartConversation();

        // Ensure map and permissions are ready and show current location
        try { await TryShowCurrentLocationAsync(); } catch { }
    }

    private void OnVmTripRestarted(object? sender, EventArgs e)
    {
        try
        {
            TripCalendarControl?.SelectedDateRange = null;
            try { InterestsChipsDesktop.SelectedItem = null; } catch { }
            try { InterestsChips.SelectedItem = null; } catch { }

            // Clear the map
            try { ClearLayerMarkers(ActiveMainTileLayer); } catch { }

            // Restore the device pin
            _ = TryShowCurrentLocationAsync();
        }
        catch { }
    }

    private DataTemplate CreateDisabledEditorTemplate()
    {
        return new DataTemplate(() =>
        {
            // Editor
            var editor = new Editor
            {
                BackgroundColor = Microsoft.Maui.Graphics.Colors.Transparent,
                FontSize = 16,
                Placeholder = "Type Message...",
                PlaceholderColor = Microsoft.Maui.Graphics.Color.FromArgb("#b7a27a"),
                TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#73623c"),
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Fill,
                Margin = new Thickness(0),
                MaximumHeightRequest = 100
            };

            // Send button (wired but the whole template will be input-transparent)
            var sendButton = new Button
            {
                BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#73623c"),
                Padding = 8,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                FontSize = 18,
                FontFamily = "MauiSampleFontIcon",
                Text = "",
                TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#fff7e7"),
                CornerRadius = 18,
                WidthRequest = 40,
                HeightRequest = 40
            };
            try { sendButton.Command = AssistRequestCommand; sendButton.CommandParameter = editor; } catch { }

            var innerGrid = new Grid { VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Fill };
            innerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            innerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            innerGrid.Children.Add(editor);
            Grid.SetColumn(editor, 0);
            innerGrid.Children.Add(sendButton);
            Grid.SetColumn(sendButton, 1);

            var frame = new Frame
            {
                HasShadow = false,
                Padding = 8,
                CornerRadius = 20,
                BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#fff7e7"),
                BorderColor = Microsoft.Maui.Graphics.Color.FromArgb("#e0d2b8"),
                Content = innerGrid
            };

            // Disable interaction at the template level
            frame.InputTransparent = true;

            var root = new Grid { Padding = 8, InputTransparent = true };
            root.Children.Add(frame);
            return root;
        });
    }

    private void TryStartConversation()
    {
        if (_vm != null && _vm.AssistItems.Count == 0)
        {
            if (_vm.StartConversationCommand.CanExecute(null))
                _vm.StartConversationCommand.Execute(null);
        }
    }

    private async void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        try
        {
            if (e.PropertyName == nameof(TravelPlannerViewModel.Destination))
            {
                await UpdateMainMapForDestinationAsync();
            }
            else if (e.PropertyName is nameof(TravelPlannerViewModel.SelectedDay) or nameof(TravelPlannerViewModel.Itinerary))
            {
                await ShowSelectedDayOnMapAsync();
            }
            else if (e.PropertyName == nameof(TravelPlannerViewModel.IsItineraryDrawerOpen) && _isDesktop)
            {
                await AnimateDesktopDrawerAsync(_vm.IsItineraryDrawerOpen);
            }
            else if (e.PropertyName == nameof(TravelPlannerViewModel.IsItineraryDrawerOpen) && !_isDesktop && _vm.IsItineraryDrawerOpen && BottomSheet != null)
            {
                // On phones, opening the itinerary closes the chat sheet completely.
                BottomSheet.State = BottomSheetState.Hidden;
            }
            else if (e.PropertyName == nameof(TravelPlannerViewModel.Step))
            {
                if (BindingContext is not TravelPlannerViewModel vm)
                    return;

                // On phones, the chat sheet closes once the itinerary starts to generate.
                if (vm.Step == ConversationStep.Building && !_isDesktop && BottomSheet != null)
                    BottomSheet.State = BottomSheetState.Hidden;

                bool isDone = vm.Step == ConversationStep.Done;

                // Disable both mobile and desktop AssistViews once the plan is generated.
                if (AssistView != null)
                    AssistView.IsEnabled = !isDone;
                if (DesktopAssistView != null)
                    DesktopAssistView.IsEnabled = !isDone;
            }
        }
        catch { }
    }

    private void OnStateChanged(object sender, StateChangedEventArgs args)
    {
        // On phones, opening the chat collapses the itinerary.
        if (!_isDesktop && args.NewState is BottomSheetState.HalfExpanded or BottomSheetState.FullExpanded)
            _vm.IsItineraryDrawerOpen = false;

        if (args.NewState == BottomSheetState.HalfExpanded)
        {
            // Hide the floating AI button while the sheet is half-expanded
            if (AiButton != null)
            {
                AiButton.TranslateToAsync(0, -400, 250, Easing.CubicOut);
            }
        }
        if (args.NewState == BottomSheetState.Hidden)
        {
            // Show the floating AI button again when the sheet is hidden
            if (AiButton != null)
            {
                AiButton.TranslateToAsync(0, -10, 250, Easing.CubicOut);
            }
        }
        if (args.NewState == BottomSheetState.Collapsed)
        {
            // Keep the AI button hidden when the sheet is collapsed (visible but not fully hidden)
            if (AiButton != null)
            {
                AiButton.TranslateToAsync(0, -100, 250, Easing.CubicOut);
            }
        }
    }

    private void OnAiButtonTapped(object sender, Microsoft.Maui.Controls.TappedEventArgs e)
    {
        // Toggle bottom sheet
        BottomSheet.IsOpen = !BottomSheet.IsOpen;
        if (BottomSheet.IsOpen)
        {
            // Ensure conversation has started (mobile only)
            if (BindingContext is TravelPlannerViewModel vm && vm.AssistItems.Count == 0)
            {
                if (vm.StartConversationCommand.CanExecute(null))
                    vm.StartConversationCommand.Execute(null);
            }
            if (AiButton != null)
                {
                    _ = AiButton.TranslateToAsync(0, -400, 250, Easing.CubicOut);
                }
        }
        else
        {
            if (AiButton != null)
            {
                _ = AiButton.TranslateToAsync(0, -10, 250, Easing.CubicOut);
            }
        }
    }

    private int _drawerAnimationId;

    // Desktop only: the Itinerary slides in from the right while the Trip Assistant slides out to the left,
    // and the reverse when the Trip Assistant comes back.
    private async Task AnimateDesktopDrawerAsync(bool showItinerary)
    {
        var assistant = DesktopAiPanel;
        var itinerary = ItineraryPaneDesktop;
        var distance = assistant.Width;
        if (distance <= 0)
        {
            assistant.IsVisible = !showItinerary;
            itinerary.IsVisible = showItinerary;
            return;
        }

        var id = ++_drawerAnimationId;
        const uint duration = 300;
        var easing = Easing.CubicInOut;

        if (showItinerary)
        {
            itinerary.IsVisible = true;
            itinerary.TranslationX = distance;
            await Task.WhenAll(
                assistant.TranslateToAsync(-distance, 0, duration, easing),
                itinerary.TranslateToAsync(0, 0, duration, easing));
            if (id != _drawerAnimationId)
                return;
            assistant.IsVisible = false;
            assistant.TranslationX = 0;
        }
        else
        {
            assistant.IsVisible = true;
            assistant.TranslationX = -distance;
            await Task.WhenAll(
                itinerary.TranslateToAsync(distance, 0, duration, easing),
                assistant.TranslateToAsync(0, 0, duration, easing));
            if (id != _drawerAnimationId)
                return;
            itinerary.IsVisible = false;
            itinerary.TranslationX = 0;
        }
    }
    private void OnKeyboardVisibilityChanged(object? sender, bool isVisible)
    {
        if (!isVisible)
            return;
        // Expand the chat surface so the composer stays above the keyboard.
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (BottomSheet != null)
                BottomSheet.State = BottomSheetState.FullExpanded;
        });
    }

    private async Task ExecuteAssistRequestAsync(object? parameter)
    {
        try
        {
            // Ensure conversation started before handling first request
            TryStartConversation();

            // Determine which AssistView to use based on platform
            var activeAssistView = _isDesktop ? DesktopAssistView : AssistView;

            // If caller passed the Editor element as parameter, read text directly from it (reliable
            // even when template bindings haven't propagated); otherwise, fall back to AssistView.InputText.
            string? text = null;
            if (parameter is Microsoft.Maui.Controls.Editor paramEditor)
            {
                text = paramEditor.Text;
                _vm?.AssistItems.Add(new AssistItem { Text = text, IsRequested = true });
                paramEditor.Unfocus();
                // Clear the editor immediately (mirrors default send behaviour)
                paramEditor.Text = string.Empty;

                // Replace the active editor template with a disabled variant
                if (!_composerDisabledAfterFirstSend)
                {
                    _composerDisabledAfterFirstSend = true;

                    try
                    {
                        var disabledTemplate = CreateDisabledEditorTemplate();
                        if (AssistView != null)
                            AssistView.EditorViewTemplate = disabledTemplate;
                        if (DesktopAssistView != null)
                            DesktopAssistView.EditorViewTemplate = disabledTemplate;
                    }
                    catch { }
                }
            }
            else
            {
                text = activeAssistView?.InputText;
                if (activeAssistView != null)
                    activeAssistView.InputText = string.Empty;
            }

            if (string.IsNullOrWhiteSpace(text))
                return;

            // If we are in the guided conversation flow, route the input to the ViewModel, not to the LLM.
            if (BindingContext is TravelPlannerViewModel vm)
            {
                if (vm.Step is ConversationStep.Destination or ConversationStep.Dates or ConversationStep.TripType
                    or ConversationStep.Interests or ConversationStep.Budget or ConversationStep.ActivityLevel)
                {
                    // Important: yield to let SfAIAssistView append the user's message first,
                    // so our predefined follow-up appears AFTER the user's message.
                    await Task.Yield();
                    await Task.Delay(10);

                    if (vm.HandleUserInputCommand.CanExecute(text))
                        vm.HandleUserInputCommand.Execute(text);
                    return; // Stop here; follow-up questions are asked by the ViewModel
                }
            }

            // Otherwise, fall back to generic AI chat for ad-hoc questions
            if (_vm.FallbackAiQueryCommand.CanExecute(text))
                _vm.FallbackAiQueryCommand.Execute(text);
        }
        catch (Exception ex)
        {
            _vm?.AssistItems.Add(new AssistItem { Text = $"Error: {ex.Message}", IsRequested = false });
        }
    }

    private void OnRestartTripClicked(object sender, EventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm)
                return;

            // All conversation/trip state is reset by the ViewModel; the page only
            // clears view-owned state in response to the TripRestarted notification.
            if (vm.RestartTripCommand.CanExecute(null))
                vm.RestartTripCommand.Execute(null);

            // Re-enable both composers explicitly
            if (AssistView != null)
                AssistView.IsEnabled = true;
            if (DesktopAssistView != null)
                DesktopAssistView.IsEnabled = true;

            ResetComposerTemplates();
        }
        catch { }
    }

    /// <summary>
    /// Restores the original (enabled) editor template after a restart.
    /// </summary>
    private void ResetComposerTemplates()
    {
        try
        {
            _composerDisabledAfterFirstSend = false;
            var template = this.Resources.ContainsKey("CustomEditorTemplate") ? this.Resources["CustomEditorTemplate"] as DataTemplate : null;
            if (template != null)
            {
                if (AssistView != null)
                    AssistView.EditorViewTemplate = template;
                if (DesktopAssistView != null)
                    DesktopAssistView.EditorViewTemplate = template;
            }
            else
            {
                // Fallback: reassign current templates to force a refresh
                if (AssistView != null)
                    AssistView.EditorViewTemplate = AssistView.EditorViewTemplate;
                if (DesktopAssistView != null)
                    DesktopAssistView.EditorViewTemplate = DesktopAssistView.EditorViewTemplate;
            }
        }
        catch { }
    }

    private void OnCalendarSelectionChanged(object? sender, CalendarSelectionChangedEventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm)
                return;

            var range = TripCalendarControl?.SelectedDateRange;
            vm.StageDateRange(range?.StartDate, range?.EndDate);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnCalendarSelectionChanged error: {ex}");
        }
    }

    private void OnSuggestionTapped(object? sender, Microsoft.Maui.Controls.TappedEventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm)
                return;
            var text = e?.Parameter as string;
            if (string.IsNullOrWhiteSpace(text))
                return;

            // Add the tapped suggestion as a user request and forward to the ViewModel
            vm.AssistItems.Add(new AssistItem { Text = text, IsRequested = true });

            if (vm.HandleUserInputCommand.CanExecute(text))
                vm.HandleUserInputCommand.Execute(text);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnSuggestionTapped error: {ex}");
        }
    }

    private void OnCalendarOkClicked(object? sender, EventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm)
                return;

            if (vm.CommitDateRangeCommand.CanExecute(null))
                vm.CommitDateRangeCommand.Execute(null);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnCalendarOkClicked error: {ex}");
        }
    }

    private void OnCalendarCancelClicked(object? sender, EventArgs e)
    {
        try
        {
            if (BindingContext is TravelPlannerViewModel vm && vm.CancelDateRangeCommand.CanExecute(null))
                vm.CancelDateRangeCommand.Execute(null);

            // Clear the calendar selection so the visual state matches the cancelled range.
            try { TripCalendarControl?.SelectedDateRange = null; }
            catch { }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnCalendarCancelClicked error: {ex}");
        }
    }

    private async Task UpdateMainMapForDestinationAsync()
    {
        try
        {
            if (_vm == null)
                return;

            var query = _vm.Destination?.Trim();
            if (string.IsNullOrWhiteSpace(query))
                return;

            // iOS CLGeocoder may throw NSError for invalid/unresolvable inputs; guard it.
            IEnumerable<Location>? results = null;
            try
            {
                results = await Geocoding.GetLocationsAsync(query);
            }
            catch
            {
                // Other transient/network errors
                return;
            }

            var first = results?.FirstOrDefault();
            if (first == null)
                return;

            var destLocation = new Location(first.Latitude, first.Longitude);

            // Update markers on active main layer
            var mainLayer = ActiveMainTileLayer;
            if (mainLayer != null)
            {
                ClearLayerMarkers(mainLayer);

                CustomMarker temp = new CustomMarker();
                temp.Latitude = destLocation.Latitude;
                temp.Longitude = destLocation.Longitude;
                temp.Name = query;
                temp.Area = "Local Area";

                MapMarkerCollection mapMarkers = new MapMarkerCollection();
                mapMarkers.Add(temp);
                mainLayer.Markers = mapMarkers;

                mainLayer.Center = new MapLatLng { Latitude = destLocation.Latitude, Longitude = destLocation.Longitude };
                if (mainLayer.ZoomPanBehavior == null)
                    mainLayer.ZoomPanBehavior = new MapZoomPanBehavior { ZoomLevel = 13 };
                else
                    mainLayer.ZoomPanBehavior.ZoomLevel = 13;
            }
        }
        catch { }
    }

    private static async Task<Location?> LocateAsync(string? query)
    {
        try
        {
            return (await Geocoding.GetLocationsAsync(query ?? string.Empty))?.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    // Shows the selected day's places on the map as numbered stops in visiting order (morning, afternoon,
    // evening), joined by a route line. Places without AI coordinates are located by name and destination;
    // places that cannot be found get no stop.
    private async Task ShowSelectedDayOnMapAsync()
    {
        var version = ++_dayMapVersion;
        var mainLayer = ActiveMainTileLayer;
        if (mainLayer == null || _vm == null)
            return;

        var day = _vm.SelectedDay;
        if (day == null)
        {
            mainLayer.Markers = new MapMarkerCollection();
            RemoveRouteLayer(mainLayer);
            return;
        }

        var stops = new List<CustomMarker>();
        Location? centre = null;
        var sampleOffset = 0;
        foreach (var attraction in new[] { day.Morning, day.Afternoon, day.Evening }.SelectMany(b => b.Attractions))
        {
            double? lat = attraction.Latitude;
            double? lon = attraction.Longitude;
            if (lat == null || lon == null)
            {
                if (_vm.Itinerary?.IsSample == true)
                {
                    // Sample places have no coordinates: spread them around the destination centre.
                    centre ??= await LocateAsync(_vm.Destination);
                    if (centre == null)
                        continue;
                    lat = centre.Latitude + 0.01 * sampleOffset;
                    lon = centre.Longitude + 0.01 * sampleOffset;
                    sampleOffset++;
                }
                else
                {
                    var found = await LocateAsync($"{attraction.Name}, {_vm.Destination}");
                    if (found == null)
                        continue;
                    lat = found.Latitude;
                    lon = found.Longitude;
                }
            }

            // Keep the point the stop is drawn at, so tapping the place zooms to the same spot.
            attraction.Latitude = lat;
            attraction.Longitude = lon;

            stops.Add(new CustomMarker
            {
                Latitude = lat.Value,
                Longitude = lon.Value,
                Name = attraction.Name,
                Area = attraction.Category,
                Order = stops.Count + 1,
            });
        }

        // A newer day or plan was selected while the places were being located.
        if (version != _dayMapVersion)
            return;

        var markers = new MapMarkerCollection();
        foreach (var stop in stops)
            markers.Add(stop);
        mainLayer.Markers = markers;
        ShowRouteLayer(mainLayer, stops);

        if (stops.Count > 0)
            CenterMap(mainLayer, stops[0].Latitude, stops[0].Longitude, 13);
    }

    // Connects the day's stops in visiting order with one line.
    private void ShowRouteLayer(MapTileLayer layer, List<CustomMarker> stops)
    {
        RemoveRouteLayer(layer);
        if (stops.Count < 2)
            return;

        var route = new MapPolylineLayer();
        route.Polylines.Add(new MapPolyline
        {
            Points = new ObservableCollection<MapLatLng>(stops.Select(s => new MapLatLng { Latitude = s.Latitude, Longitude = s.Longitude })),
            Stroke = Microsoft.Maui.Graphics.Color.FromArgb("#1E88E5"),
            StrokeThickness = 3
        });
        layer.Sublayers.Add(route);
        _dayRouteLayer = route;
    }

    private void RemoveRouteLayer(MapTileLayer layer)
    {
        if (_dayRouteLayer != null)
            layer.Sublayers.Remove(_dayRouteLayer);
        _dayRouteLayer = null;
    }

    // Zooms the map to a place picked in the day plan, with its stop in the centre.
    private async void OnPlaceSelected(object? sender, Attraction place)
    {
        try
        {
            await ZoomToPlaceAsync(place);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnPlaceSelected error: {ex}");
        }
    }

    private async Task ZoomToPlaceAsync(Attraction place)
    {
        var mainLayer = ActiveMainTileLayer;
        if (mainLayer == null || _vm == null)
            return;

        double? lat = place.Latitude;
        double? lon = place.Longitude;
        if (lat == null || lon == null)
        {
            var found = await LocateAsync($"{place.Name}, {_vm.Destination}");
            if (found == null)
                return;
            lat = found.Latitude;
            lon = found.Longitude;
            place.Latitude = lat;
            place.Longitude = lon;
        }

        CenterMap(mainLayer, lat.Value, lon.Value, 16);
        ShowPlaceHighlight(mainLayer, lat.Value, lon.Value);
    }

    // Light-blue ripple drawn beneath the pin of the place picked in the itinerary.
    // The highlight is added to the same marker set as the pins, so both appear together.
    private CustomMarker? _placeHighlight;

    private void ShowPlaceHighlight(MapTileLayer layer, double latitude, double longitude)
    {
        var highlight = new CustomMarker { Latitude = latitude, Longitude = longitude, IsHighlight = true };
        _placeHighlight = highlight;

        var markers = new MapMarkerCollection { highlight };
        if (layer.Markers != null)
        {
            foreach (var marker in layer.Markers)
            {
                if (marker is not CustomMarker { IsHighlight: true })
                    markers.Add(marker);
            }
        }
        layer.Markers = markers;
        _ = RemovePlaceHighlightLaterAsync(layer, highlight);
    }

    private async Task RemovePlaceHighlightLaterAsync(MapTileLayer layer, CustomMarker highlight)
    {
        await Task.Delay(4000);
        if (_placeHighlight != highlight)
            return;

        _placeHighlight = null;
        var markers = new MapMarkerCollection();
        foreach (var marker in layer.Markers)
        {
            if (marker != highlight)
                markers.Add(marker);
        }
        layer.Markers = markers;
    }
    private static void CenterMap(MapTileLayer layer, double latitude, double longitude, double zoomLevel)
    {
        layer.Center = new MapLatLng { Latitude = latitude, Longitude = longitude };
        if (layer.ZoomPanBehavior == null)
            layer.ZoomPanBehavior = new MapZoomPanBehavior { ZoomLevel = zoomLevel };
        else
            layer.ZoomPanBehavior.ZoomLevel = zoomLevel;
    }

    // Try to obtain device current location and show it on the active main map layer
    private async Task TryShowCurrentLocationAsync()
    {
        try
        {
            // Check and request runtime permission
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }
            if (status != PermissionStatus.Granted)
                return;

            var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10));
            var location = await Geolocation.GetLocationAsync(request);
            if (location == null) return;

            var mainLayer = ActiveMainTileLayer;
            if (mainLayer == null) return;

            // Remove previous device marker if present
            try { if (_currentLocationMarker != null) RemoveLayerMarker(mainLayer, _currentLocationMarker); } catch { }

            CustomMarker temp = new CustomMarker();
            temp.Latitude = location.Latitude;
            temp.Longitude = location.Longitude;
            temp.Name = "Your Location";
            temp.Area = "Local Area";
            _currentLocationMarker = new MapMarker
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                BindingContext = temp
            };

            MapMarkerCollection mapMarkers = new MapMarkerCollection();
            mapMarkers.Add(temp);
            mainLayer.Markers = mapMarkers;

            System.Diagnostics.Debug.WriteLine($"Created marker with tooltip: 'Your Location'");

            // Ensure UI-thread map updates
            await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() =>
            {
                try
                {
                    // Center and zoom
                    mainLayer.Center = new MapLatLng { Latitude = location.Latitude, Longitude = location.Longitude };
                    if (mainLayer.ZoomPanBehavior == null)
                        mainLayer.ZoomPanBehavior = new MapZoomPanBehavior { ZoomLevel = 13 };
                    else
                        mainLayer.ZoomPanBehavior.ZoomLevel = 13;
                }
                catch { }
            });
        }
        catch { }
    }

    // Helpers to manipulate MapTileLayer.Markers safely across Syncfusion versions
    private void ClearLayerMarkers(Syncfusion.Maui.Maps.MapTileLayer? layer)
    {
        if (layer == null) return;
        try
        {
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    var markers = layer.Markers;
                    if (markers == null)
                    {
                        var propInit = layer.GetType().GetProperty("Markers");
                        if (propInit != null && propInit.CanWrite)
                        {
                            propInit.SetValue(layer, new System.Collections.Generic.List<Syncfusion.Maui.Maps.MapMarker>());
                        }
                        return;
                    }

                    if (markers is System.Collections.IList list)
                    {
                        list.Clear();
                        return;
                    }

                    var prop = layer.GetType().GetProperty("Markers");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(layer, new System.Collections.Generic.List<Syncfusion.Maui.Maps.MapMarker>());
                        return;
                    }

                    var clearMethod = markers.GetType().GetMethod("Clear");
                    clearMethod?.Invoke(markers, null);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"ClearLayerMarkers error: {ex}");
                }
            });
        }
        catch (Exception exOuter)
        {
            System.Diagnostics.Debug.WriteLine($"ClearLayerMarkers outer error: {exOuter}");
        }
    }

    private void RemoveLayerMarker(Syncfusion.Maui.Maps.MapTileLayer? layer, Syncfusion.Maui.Maps.MapMarker marker)
    {
        if (layer == null || marker == null) return;
        try
        {
            var markers = layer.Markers;
            if (markers is System.Collections.IList list)
            {
                list.Remove(marker);
                return;
            }

            var prop = layer.GetType().GetProperty("Markers");
            if (prop != null && prop.CanRead && prop.CanWrite)
            {
                var existing = prop.GetValue(layer) as System.Collections.Generic.IEnumerable<Syncfusion.Maui.Maps.MapMarker>;
                if (existing != null)
                {
                    var newList = new System.Collections.Generic.List<Syncfusion.Maui.Maps.MapMarker>(existing);
                    newList.Remove(marker);
                    prop.SetValue(layer, newList);
                }
                return;
            }

            var removeMethod = markers?.GetType().GetMethod("Remove");
            removeMethod?.Invoke(markers, new object[] { marker });
        }
        catch { }
    }

    private void OnSelectInterestsClicked(object? sender, EventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm) return;
            vm.IsInterestsPopupVisible = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnSelectInterestsClicked error: {ex}");
        }
    }

    private void OnInterestsCancelClicked(object? sender, EventArgs e)
    {
        try
        {
            if (BindingContext is TravelPlannerViewModel vm && vm.CancelInterestsCommand.CanExecute(null))
                vm.CancelInterestsCommand.Execute(null);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnInterestsCancelClicked error: {ex}");
        }
    }

    private void OnChipsSelectionChanged(object? sender, Syncfusion.Maui.Toolkit.Chips.SelectionChangedEventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm) return;

            // Clear and rebuild selected interests from the chip group

            string selectedItem =  (string)e.AddedItem!;
            string removedItem = (string)e.RemovedItem!;
            if (selectedItem != null)
            {
                vm.SelectedInterests.Add(selectedItem);
            }
            if(removedItem != null) {
            vm.SelectedInterests.Remove(removedItem);
            }
            // Clear any previous validation error when the user changes selection
            vm.InterestsErrorMessage = string.Empty;
            ErrorText.HeightRequest = 0;
            ErrorTextDesktop.HeightRequest = 0;
            System.Diagnostics.Debug.WriteLine($"Selected interests updated: {string.Join(", ", vm.SelectedInterests)}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnChipsSelectionChanged error: {ex}");
        }
    }

    private async void OnInterestsConfirmClicked(object? sender, EventArgs e)
    {
        try
        {
            if (BindingContext is not TravelPlannerViewModel vm)
                return;

            if (vm.ConfirmInterestsCommand.CanExecute(null))
                vm.ConfirmInterestsCommand.Execute(null);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnInterestsConfirmClicked error: {ex}");
        }
    }
}

public class CustomMarker : MapMarker
{
    public string? Name { get; set; }
    public string? Area { get; set; }
    public int Order { get; set; }
    public bool IsStop => Order > 0;
    public bool IsHighlight { get; set; }
    public bool IsDevicePin => Order == 0 && !IsHighlight;
}
