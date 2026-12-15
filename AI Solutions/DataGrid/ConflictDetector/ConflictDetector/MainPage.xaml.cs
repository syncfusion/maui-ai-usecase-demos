using ConflictDetector.Models;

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

    private void OnConflictSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is CollectionView list)
            list.SelectedItem = null;

        if (BindingContext is ViewModels.ConflictDetectorViewModel viewModel && e.CurrentSelection.FirstOrDefault() is ConflictPairRow row)
            viewModel.SelectPairCommand.Execute(row);
    }
}
