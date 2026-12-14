using AIDispatchLoadPlanner.ViewModels.Intake;
using Syncfusion.Maui.ListView;

namespace AIDispatchLoadPlanner.Views.Intake;

/// <summary>Page 1. Code-behind only forwards list taps to commands; all behaviour is in the ViewModel.</summary>
public partial class PackageIntakeView : ContentView
{
    private readonly PackageIntakeViewModel _viewModel;

    public PackageIntakeView(PackageIntakeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        var count = viewModel.Packages.Count;
        Loaded += async (_, _) => await _viewModel.LoadAsync();
    }

    private void OnPackageTapped(object? sender, Syncfusion.Maui.ListView.ItemTappedEventArgs e)
    {
        if (e.DataItem is PackageRowViewModel row) _viewModel.OpenPackageCommand.Execute(row);
    }

    private void OnVehicleTapped(object? sender, Syncfusion.Maui.ListView.ItemTappedEventArgs e)
    {
        if (e.DataItem is VehicleRowViewModel row) _viewModel.OpenVehicleCommand.Execute(row);
    }
}
