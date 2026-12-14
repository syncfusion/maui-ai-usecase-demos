using AIDispatchLoadPlanner.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AIDispatchLoadPlanner.ViewModels;

public sealed partial class StepItemViewModel : ObservableObject
{
    public StepItemViewModel(AppStep step, string title)
    {
        Step = step;
        Title = title;
    }

    public AppStep Step { get; }
    public int Number => (int)Step;
    public string Title { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutomationName), nameof(Marker))]
    private bool _isCurrent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutomationName), nameof(Marker))]
    private bool _isComplete;

    [ObservableProperty]
    private bool _isEnabled;

    /// <summary>A check mark for finished steps, otherwise the step number.</summary>
    public string Marker => IsComplete && !IsCurrent ? "\uE5CA" : Number.ToString();
    public bool ShowsCheck => IsComplete && !IsCurrent;
    public bool ShowsNumber => !ShowsCheck;
    public string AutomationName =>
        $"Step {Number}, {Title}" + (IsCurrent ? ", current" : IsComplete ? ", completed" : "");

    partial void OnIsCompleteChanged(bool value) => NotifyCheck();
    partial void OnIsCurrentChanged(bool value) => NotifyCheck();

    private void NotifyCheck()
    {
        OnPropertyChanged(nameof(ShowsCheck));
        OnPropertyChanged(nameof(ShowsNumber));
    }
}
