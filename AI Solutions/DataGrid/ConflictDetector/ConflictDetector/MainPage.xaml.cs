using ConflictDetector.Models;
using ConflictDetector.ViewModels;

namespace ConflictDetector;

public partial class MainPage : ContentPage
{
    private const double MaxContentWidth = 1040;

    public MainPage()
    {
        InitializeComponent();
        ConflictList.SelectionChanged += (_, e) =>
        {
            ConflictList.SelectedItem = null;

            if (BindingContext is ConflictDetectorViewModel viewModel && e.AddedItems.FirstOrDefault() is ConflictPairRow row)
                viewModel.SelectPairCommand.Execute(row);
        };
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ContentRoot.WidthRequest = Math.Min(MaxContentWidth, width);
    }
}
