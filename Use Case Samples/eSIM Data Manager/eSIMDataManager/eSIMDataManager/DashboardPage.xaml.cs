using eSIMDataManager.Models;
using eSIMDataManager.ViewModels;

namespace eSIMDataManager;

public partial class DashboardPage : ContentPage
{
    private readonly DemoPage popupActions;
    private bool isPageLoaded;

    public DashboardPage(MainViewModel viewModel)
    {
        InitializeComponent();
        popupActions = new DemoPage(viewModel);
        BindingContext = viewModel;
        Content = new Grid
        {
            Children =
            {
                Content,
                popupActions.QrPopupView,
                popupActions.TopUpPopupView,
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

    private void QrActiveClicked(object? sender, EventArgs e) => popupActions.QrActiveClicked(sender, e);
    private void TopUpActiveClicked(object? sender, EventArgs e) => popupActions.TopUpActiveClicked(sender, e);
}
