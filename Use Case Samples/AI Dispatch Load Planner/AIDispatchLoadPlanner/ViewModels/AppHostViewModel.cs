using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels;

/// <summary>
/// State of the single-window shell: step indicator, current page, layout mode, loading of local data
/// and the one modal host. No business rules live here; it only mirrors the pure services.
/// </summary>
public sealed partial class AppHostViewModel : ObservableObject
{
    private static readonly DateTime DemoPlanningDate = new(2026, 3, 2);

    private readonly NavigationService _navigation;
    private readonly LayoutService _layout;
    private readonly ModalService _modal;
    private readonly DispatchSessionService _session;
    private readonly IDispatchDataService _data;
    private readonly ISeedSource _seedSource;

    public AppHostViewModel(
        NavigationService navigation, LayoutService layout, ModalService modal,
        DispatchSessionService session, IDispatchDataService data, ISeedSource seedSource)
    {
        _navigation = navigation;
        _layout = layout;
        _modal = modal;
        _session = session;
        _data = data;
        _seedSource = seedSource;

        Steps = new ObservableCollection<StepItemViewModel>
        {
            new(AppStep.PackageIntake, "Package Intake"),
            new(AppStep.DispatchPlanReview, "Dispatch Plan Review"),
            new(AppStep.ApprovedDispatchPlan, "Approved Dispatch Plan")
        };

        _navigation.StepChanged += (_, _) => RefreshSteps();
        _session.Changed += (_, _) => RefreshSteps();
        _layout.LayoutChanged += (_, _) => OnPropertyChanged(nameof(IsDesktopLayout));
        _layout.LayoutChanged += (_, _) => OnPropertyChanged(nameof(IsMobileLayout));
        _modal.Changed += (_, _) => RefreshModal();
        RefreshSteps();
    }

    public ObservableCollection<StepItemViewModel> Steps { get; }

    public string AppName => "AI Dispatch Load Planner";
    public string ContextLine => $"Dallas DC  \u00B7  {DemoPlanningDate:ddd, MMM d, yyyy}";

    public bool IsDesktopLayout => _layout.IsDesktopLayout;
    public bool IsMobileLayout => !_layout.IsDesktopLayout;

    public bool IsIntakeVisible => _navigation.CurrentStep == AppStep.PackageIntake;
    public bool IsReviewVisible => _navigation.CurrentStep == AppStep.DispatchPlanReview;
    public bool IsApprovedVisible => _navigation.CurrentStep == AppStep.ApprovedDispatchPlan;
    public bool ShowIntake => IsReady && IsIntakeVisible;
    public bool ShowReview => IsReady && IsReviewVisible;
    public bool ShowApproved => IsReady && IsApprovedVisible;

    public string MobileStepText
    {
        get
        {
            var current = Steps.First(s => s.IsCurrent);
            return $"Step {current.Number} of {Steps.Count}  \u00B7  {current.Title}";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLoadError), nameof(IsReady), nameof(ShowIntake), nameof(ShowReview), nameof(ShowApproved))]
    private string? _loadError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReady), nameof(ShowIntake), nameof(ShowReview), nameof(ShowApproved))]
    private bool _isLoading = true;

    public bool HasLoadError => !string.IsNullOrEmpty(LoadError);
    public bool IsReady => !IsLoading && !HasLoadError;

    // Modal host mirror (see ModalService).
    [ObservableProperty] private string _modalTitle = "";
    [ObservableProperty] private object? _modalContent;
    [ObservableProperty] private string? _modalPrimaryText;
    [ObservableProperty] private string? _modalSecondaryText;
    [ObservableProperty] private bool _isDialogOpen;
    [ObservableProperty] private bool _isSheetOpen;

    public bool HasModalPrimary => !string.IsNullOrEmpty(ModalPrimaryText);
    public bool HasModalSecondary => !string.IsNullOrEmpty(ModalSecondaryText);
    public bool HasModalFooter => HasModalPrimary || HasModalSecondary;

    public void UpdateWidth(double width) => _layout.UpdateWidth(width);

    /// <summary>Loads the bundled seed data into the session. On failure the error is shown and nothing is invented.</summary>
    [RelayCommand]
    public void ReportLoadFailure(string message)
    {
        LoadError = message;
        IsLoading = false;
    }

    public async Task InitializeAsync()
    {
        IsLoading = true;
        LoadError = null;
        try
        {
            await using var stream = await _seedSource.OpenSeedAsync();
            var result = _data.Load(stream);
            if (result.IsSuccess) _session.Initialize(result.Value!);
            else LoadError = result.FirstError ?? "The local data could not be read.";
        }
        catch (Exception ex) when (ex is IOException or FileNotFoundException or UnauthorizedAccessException)
        {
            LoadError = "The local dispatch data could not be opened.";
        }
        finally
        {
            IsLoading = false;
            RefreshSteps();
        }
    }

    [RelayCommand]
    private void GoToStep(StepItemViewModel? step)
    {
        if (step is not null) _navigation.NavigateTo(step.Step);
    }

    [RelayCommand] private void ModalPrimary() => _modal.Close(ModalOutcome.Primary, ModalContent);
    [RelayCommand] private void ModalSecondary() => _modal.Close(ModalOutcome.Secondary);
    [RelayCommand] public void DismissModal() => _modal.Close(ModalOutcome.Dismissed);

    /// <summary>
    /// A container (dialog or sheet) closed itself, e.g. by tapping outside or swiping down. Only counts as a
    /// dismissal if that container is still the active one; a layout flip closes the old container on purpose.
    /// </summary>
    public void OnContainerClosed(ModalPresentation container)
    {
        if (_modal.Presentation == container) _modal.Close(ModalOutcome.Dismissed);
    }

    private void RefreshSteps()
    {
        var current = _navigation.CurrentStep;
        foreach (var step in Steps)
        {
            step.IsCurrent = step.Step == current;
            step.IsComplete = (int)step.Step < (int)current || (step.Step == AppStep.ApprovedDispatchPlan && _session.Plan?.IsReadOnly == true);
            step.IsEnabled = step.Step != current && _navigation.CanNavigateTo(step.Step);
        }
        OnPropertyChanged(nameof(IsIntakeVisible));
        OnPropertyChanged(nameof(IsReviewVisible));
        OnPropertyChanged(nameof(IsApprovedVisible));
        OnPropertyChanged(nameof(ShowIntake));
        OnPropertyChanged(nameof(ShowReview));
        OnPropertyChanged(nameof(ShowApproved));
        OnPropertyChanged(nameof(MobileStepText));
    }

    private void RefreshModal()
    {
        var request = _modal.Current;
        ModalTitle = request?.Title ?? "";
        ModalContent = request?.Content;
        ModalPrimaryText = request?.PrimaryText;
        ModalSecondaryText = request?.SecondaryText;
        IsDialogOpen = _modal.Presentation == ModalPresentation.Dialog;
        IsSheetOpen = _modal.Presentation == ModalPresentation.BottomSheet;
        OnPropertyChanged(nameof(HasModalPrimary));
        OnPropertyChanged(nameof(HasModalSecondary));
        OnPropertyChanged(nameof(HasModalFooter));
    }
}
