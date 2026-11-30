using eSIMDataManager.ViewModels;
using Syncfusion.Maui.Core;

namespace eSIMDataManager;

public partial class StorePage : ContentPage
{
    private readonly DemoPage popupActions;
    private bool isPageLoaded;
    private bool isAllTrendingDestinationSelected = true;

    public StorePage(MainViewModel viewModel)
    {
        InitializeComponent();
        popupActions = new DemoPage(viewModel);
        BindingContext = viewModel;
        viewModel.StoreVM.SelectCountry(null);
        UpdateTrendingDestinationSelection();
        Content = new Grid
        {
            Children =
            {
                Content,
                popupActions.PurchasePopupView
            }
        };
        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
    }

    private void OnPageLoaded(object? sender, EventArgs e)
    {
        if (isPageLoaded) return;
        SizeChanged += OnPageSizeChanged;
        isPageLoaded = true;
        OnPageSizeChanged(this, EventArgs.Empty);
    }

    private void OnPageUnloaded(object? sender, EventArgs e)
    {
        if (!isPageLoaded) return;
        SizeChanged -= OnPageSizeChanged;
        isPageLoaded = false;
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        popupActions.UpdateTopUpPopupWidth(Width, Height);
    }

    private async void DashboardClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//dashboard");
    }

    private async void ProfilesClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//profiles");
    }

    private void BuyPlanClicked(object? sender, EventArgs e) => popupActions.BuyPlanClicked(sender, e);
    private void DestinationClicked(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, TrendingAllChip) && BindingContext is MainViewModel viewModel)
        {
            viewModel.StoreVM.SelectCountry(null);
            isAllTrendingDestinationSelected = true;
        }
        else
        {
            isAllTrendingDestinationSelected = false;
            popupActions.DestinationClicked(sender, e);
        }

        UpdateTrendingDestinationSelection();
    }

    private void UpdateTrendingDestinationSelection()
    {
        if (BindingContext is not MainViewModel viewModel)
            return;

        foreach (var chip in new[]
        {
            TrendingAllChip,
            TrendingJapanChip,
            TrendingUsaChip,
            TrendingFranceChip,
            TrendingKoreaChip,
            TrendingSingaporeChip,
            TrendingThailandChip,
            TrendingEuropeChip,
            TrendingAsiaPacificChip
        })
        {
            var words = (chip.Text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var destination = words.Length > 1 ? string.Join(' ', words.Skip(1)) : string.Empty;
            var isSelected = ReferenceEquals(chip, TrendingAllChip)
                ? isAllTrendingDestinationSelected
                : string.Equals(destination, viewModel.StoreVM.SelectedCountry, StringComparison.OrdinalIgnoreCase);
            var color = isSelected ? Color.FromArgb("#0649D5") : Colors.White;

            chip.Background = new SolidColorBrush(color);
            chip.TextColor = isSelected ? Colors.White : Color.FromArgb("#172842");
            chip.Stroke = new SolidColorBrush(isSelected ? Color.FromArgb("#0649D5") : Color.FromArgb("#E5EBF4"));
        }
    }
    private void FilterClicked(object? sender, EventArgs e) => popupActions.FilterClicked(sender, e);

    private void CoverageSelectionChanged(object? sender, Syncfusion.Maui.Buttons.SelectionChangedEventArgs e)
    {
        if (e.NewValue is Syncfusion.Maui.Buttons.SfSegmentItem segment && BindingContext is MainViewModel viewModel)
            viewModel.SelectCoverage(segment.Text);
    }

    private void NetworkFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) => popupActions.NetworkFilterSelected(sender, e);
    private void QuotaFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) => popupActions.QuotaFilterSelected(sender, e);
    private void DurationFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) => popupActions.DurationFilterSelected(sender, e);
    private void SortFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) => popupActions.SortFilterSelected(sender, e);

    private static readonly Shadow HoveredShadow = new() { Brush = Color.FromArgb("#24324A"), Opacity = 0.16f, Radius = 14, Offset = new Point(0, 6) };
    private static readonly Shadow RestingShadow = new() { Brush = Color.FromArgb("#24324A"), Opacity = 0.06f, Radius = 6, Offset = new Point(0, 2) };

    private void PlanCardPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.TranslationY = -2;
            card.Shadow = HoveredShadow;
        }
    }

    private void PlanCardPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Border card)
        {
            card.TranslationY = 0;
            card.Shadow = RestingShadow;
        }
    }
}
