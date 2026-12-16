using ConflictDetector.Models;
using ConflictDetector.ViewModels;
using Syncfusion.Maui.DataGrid;
using Syncfusion.Maui.DataGrid.Helper;

namespace ConflictDetector;

public partial class MainPage : ContentPage
{
    private const double MaxContentWidth = 1040;
    private const double RowPadding = 24;
    private const double LineHeight = 20;
    private const double CharWidth = 7.5;
    private const double FixedColumnsWidth = 390;

    public MainPage()
    {
        InitializeComponent();
        ConflictGrid.SelectionChanged += (_, e) =>
        {
            ConflictGrid.SelectedIndex = -1;

            if (BindingContext is ConflictDetectorViewModel viewModel && e.AddedRows?.FirstOrDefault() is ConflictPairRow row)
                viewModel.SelectPairCommand.Execute(row);
        };
        ConflictGrid.QueryRowHeight += OnQueryConflictRowHeight;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ContentRoot.WidthRequest = Math.Min(MaxContentWidth, width);
    }

    private void OnQueryConflictRowHeight(object? sender, Syncfusion.Maui.DataGrid.DataGridQueryRowHeightEventArgs e)
    {
        var dataIndex = e.RowIndex - ConflictGrid.GetHeaderIndex() - 1;
        if (dataIndex < 0 || BindingContext is not ConflictDetectorViewModel viewModel || dataIndex >= viewModel.VisiblePairs.Count)
            return;

        var pair = viewModel.VisiblePairs[dataIndex];
        var explanationWidth = Math.Max(200, ConflictGrid.Width - FixedColumnsWidth);
        var charsPerLine = Math.Max(20, explanationWidth / CharWidth);
        var lines = Math.Max(1, Math.Ceiling(pair.Explanation.Length / charsPerLine));

        e.Height = Math.Max(56, lines * LineHeight + RowPadding);
        e.Handled = true;
    }
}
