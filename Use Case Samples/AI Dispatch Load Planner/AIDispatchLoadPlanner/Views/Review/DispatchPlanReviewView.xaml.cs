using AIDispatchLoadPlanner.ViewModels.Review;

namespace AIDispatchLoadPlanner.Views.Review;

/// <summary>Page 2. All behaviour lives in <see cref="DispatchPlanReviewViewModel"/>.</summary>
public partial class DispatchPlanReviewView : ContentView
{
    public DispatchPlanReviewView(DispatchPlanReviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
