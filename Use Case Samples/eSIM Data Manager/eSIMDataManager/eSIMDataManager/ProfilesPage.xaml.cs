using eSIMDataManager.Models;
using eSIMDataManager.ViewModels;

namespace eSIMDataManager;

public partial class ProfilesPage : ContentPage
{
    private readonly DemoPage popupActions;
    private bool isPageLoaded;

    public ProfilesPage(MainViewModel viewModel)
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

    private async void DashboardClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//dashboard");
    }

    private async void StoreClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//store");
    }

    private void WorkspaceSizeChanged(object? sender, EventArgs e)
    {
        if (sender is Grid grid)
            VisualStateManager.GoToState(grid, grid.Width < 850 ? "Compact" : "Wide");
    }

    private async void CopyIccidClicked(object? sender, EventArgs e)
    {
        if (BindingContext is MainViewModel vm)
            await vm.ProfilesVM.CopyIccidCommand.ExecuteAsync(null);
    }

    private async void CopySmDpClicked(object? sender, EventArgs e)
    {
        if (BindingContext is MainViewModel vm)
            await vm.ProfilesVM.CopySmDpCommand.ExecuteAsync(null);
    }

    private async void CopyCodeClicked(object? sender, EventArgs e)
    {
        if (BindingContext is MainViewModel vm)
            await vm.ProfilesVM.CopyActivationCodeCommand.ExecuteAsync(null);
    }

    private void TopUpSelectedClicked(object? sender, EventArgs e)
    {
        popupActions.TopUpItemClicked(BindingContext is MainViewModel vm ? vm.ActiveProfile : null, e);
    }

    private void RenewSelectedClicked(object? sender, EventArgs e)
    {
        popupActions.RenewItemClicked(BindingContext is MainViewModel vm ? vm.ActiveProfile : null, e);
    }

    private void ActivateItemClicked(object? sender, EventArgs e) => popupActions.ActivateItemClicked(sender, e);
    private void QrItemClicked(object? sender, EventArgs e) => popupActions.QrItemClicked(sender, e);
    private void RenewItemClicked(object? sender, EventArgs e) => popupActions.RenewItemClicked(sender, e);
    private void TopUpItemClicked(object? sender, EventArgs e) => popupActions.TopUpItemClicked(sender, e);
}
