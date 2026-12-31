using SmartVehicleCare.ViewModels;

namespace SmartVehicleCare.Views;

public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        SizeChanged += OnSizeChanged;

        // Wire quick-action alert events (view owns the dialogs, MVVM-compliant)
        viewModel.OnShowOilChangeAlert += message => _ = DisplayAlertAsync("Oil Change", message, "OK");
        viewModel.OnShowLastFuelAlert += message => _ = DisplayAlertAsync("Last Fuel Log", message, "OK");
        viewModel.OnShowAddActionAlert += message => _ = DisplayAlertAsync("Add Action", message, "OK");
        viewModel.OnSignOutRequested += OnSignOut;
    }

    private MainViewModel VM => (MainViewModel)BindingContext;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateCompactDesktopState();
        VM.ResetToDashboard();
    }

    private async void OnSignOut()
    {
        try { await Shell.Current.GoToAsync("///welcome"); }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Navigation failed: {ex.Message}");
        }
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        UpdateCompactDesktopState();
    }

    private void UpdateCompactDesktopState()
    {
        VM.IsCompactDesktop = DeviceInfo.Platform == DevicePlatform.WinUI && Width > 0 && Width < 700;
    }

}
