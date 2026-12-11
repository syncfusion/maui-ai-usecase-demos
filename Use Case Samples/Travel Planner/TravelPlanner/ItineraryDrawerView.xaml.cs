using System.ComponentModel;
using TravelPlanner.Models;
using TravelPlanner.ViewModels;

namespace TravelPlanner;

public partial class ItineraryDrawerView : ContentView
{
    private TravelPlannerViewModel? _vm;

    public ItineraryDrawerView()
    {
        InitializeComponent();
        DayTabs.SelectionChanged += (_, _) => OnDayTabSelectionChanged();
        CloseDrawerButton.IsVisible = DeviceInfo.Idiom == DeviceIdiom.Phone;
        // On phones the wrapped day title needs more space between its lines.
        if (DeviceInfo.Idiom == DeviceIdiom.Phone)
            BannerTitleLabel.LineHeight = 1.4;
    }

    // Close button on phones: the view model's close command sets the drawer state, which closes the drawer.
    void OnCloseDrawerTapped(object? sender, TappedEventArgs e)
    {
        if (_vm?.CloseItineraryCommand.CanExecute(null) == true)
            _vm.CloseItineraryCommand.Execute(null);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_vm != null)
            _vm.PropertyChanged -= OnViewModelPropertyChanged;

        _vm = BindingContext as TravelPlannerViewModel;
        if (_vm != null)
            _vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    // The view model drives the selected day (for example after a new plan), so the tabs follow it.
    void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_vm == null)
            return;

        if (e.PropertyName is nameof(TravelPlannerViewModel.SelectedDayIndex) or nameof(TravelPlannerViewModel.Itinerary))
        {
            if (DayTabs.SelectedItem != _vm.SelectedDay)
                DayTabs.SelectedItem = _vm.SelectedDay;
        }
    }

    // The user picks a day tab; the view model keeps the selected day for the timeline.
    void OnDayTabSelectionChanged()
    {
        if (_vm?.Itinerary == null || DayTabs.SelectedItem is not ItineraryDay day)
            return;

        var index = _vm.Itinerary.Days.IndexOf(day);
        if (index >= 0 && index != _vm.SelectedDayIndex)
            _vm.SelectedDayIndex = index;
    }
}
