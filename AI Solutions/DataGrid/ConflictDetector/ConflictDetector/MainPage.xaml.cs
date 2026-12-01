using ConflictDetector.Models;
using Syncfusion.Maui.DataGrid;

namespace ConflictDetector;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private void OnConflictCellTapped(object? sender, DataGridCellTappedEventArgs e)
    {
        if (BindingContext is ViewModels.ConflictDetectorViewModel viewModel && e.RowData is ConflictPairRow row)
            viewModel.SelectPairCommand.Execute(row);
    }
}
