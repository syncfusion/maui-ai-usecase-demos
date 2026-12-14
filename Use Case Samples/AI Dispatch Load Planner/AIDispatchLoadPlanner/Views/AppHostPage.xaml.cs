using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.ViewModels;
using AIDispatchLoadPlanner.Views.Approved;
using AIDispatchLoadPlanner.Views.Intake;
using AIDispatchLoadPlanner.Views.Review;
using Syncfusion.Maui.Popup;

namespace AIDispatchLoadPlanner.Views;

/// <summary>Shell for the three workflow pages. Code-behind is view plumbing only.</summary>
public partial class AppHostPage : ContentPage
{
    private const double MaxSheetHeight = 640;

    private readonly AppHostViewModel _viewModel;
    private readonly AiEnvironmentImporter _environmentImporter;

    public AppHostPage(
     AppHostViewModel viewModel,
     PackageIntakeView intake,
     DispatchPlanReviewView review,
     ApprovedDispatchPlanView approved,
     AiEnvironmentImporter environmentImporter)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;
        _environmentImporter = environmentImporter;

        IntakeHost.Content = intake;
        ReviewHost.Content = review;
        ApprovedHost.Content = approved;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        // async void: an unhandled exception here would crash the app, so report it through the page's error state.
        try
        {
            await _environmentImporter.ImportAsync();
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            _viewModel.ReportLoadFailure(ex.Message);
        }
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        _viewModel.UpdateWidth(Width);
        LayoutSheetPopup();
    }

    // Bottom-sheet placement: full width, anchored to the bottom edge, and kept clear of the system safe area.
    private void LayoutSheetPopup()
    {
        if (Width <= 0 || Height <= 0) return;
        var safeBottom = Math.Max(0, Padding.Bottom);
        var height = Math.Min(MaxSheetHeight, Height * 0.8);
        SheetPopup.WidthRequest = Width;
        SheetPopup.HeightRequest = height;
        SheetPopup.StartX = 0;
        SheetPopup.StartY = (int)(Height - height - safeBottom);
    }

    private void OnDialogOpened(object? sender, EventArgs e)
    {
        Dispatcher.Dispatch(() =>
        {
            DialogPopup.AutoSizeMode = PopupAutoSizeMode.None;
            DialogPopup.AutoSizeMode = PopupAutoSizeMode.Height;
        });
    }

    private void OnDialogClosed(object? sender, EventArgs e) => _viewModel.OnContainerClosed(ModalPresentation.Dialog);

    private void OnSheetClosed(object? sender, EventArgs e) => _viewModel.OnContainerClosed(ModalPresentation.BottomSheet);
}
