using ConflictDetector.Models;
using Syncfusion.Maui.DataGrid;

namespace ConflictDetector;

public partial class MainPage : ContentPage
{
    private const double MaxContentWidth = 1040;

    public MainPage()
    {
        InitializeComponent();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ContentRoot.WidthRequest = Math.Min(MaxContentWidth, width);
    }

    private void OnConflictCellTapped(object? sender, DataGridCellTappedEventArgs e)
    {
        if (BindingContext is ViewModels.ConflictDetectorViewModel viewModel && e.RowData is ConflictPairRow row)
            viewModel.SelectPairCommand.Execute(row);
    }
}
