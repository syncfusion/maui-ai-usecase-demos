using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.ViewModels.Approved;
using Syncfusion.Maui.DataGrid;

namespace AIDispatchLoadPlanner.Views.Approved;

/// <summary>Page 3. Code-behind only registers the grid for export and forwards row taps to a command.</summary>
public partial class ApprovedDispatchPlanView : ContentView
{
    private readonly ApprovedDispatchPlanViewModel _viewModel;

    public ApprovedDispatchPlanView(ApprovedDispatchPlanViewModel viewModel, ManifestExportService exporter)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        exporter.AttachGrid(DesktopGrid);
    }

    private void OnMobileCellTapped(object? sender, DataGridCellTappedEventArgs e)
    {
        if (e.RowData is ManifestRow row) _viewModel.OpenShipmentCommand.Execute(row);
    }
}
