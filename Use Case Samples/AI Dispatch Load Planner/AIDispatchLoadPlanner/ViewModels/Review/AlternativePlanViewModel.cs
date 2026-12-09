using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>Preview of an alternative plan. Nothing changes until the dispatcher chooses Apply.</summary>
public sealed partial class AlternativePlanViewModel : ObservableObject
{
    private readonly ModalService _modal;

    public AlternativePlanViewModel(ModalService modal, PlanPreview preview, string aiSummary)
    {
        _modal = modal;
        Preview = preview;
        AiSummary = aiSummary;
        Changes = new ObservableCollection<string>(preview.Changes.Select(c => c.Description));
    }

    public PlanPreview Preview { get; }
    public string AiSummary { get; }
    public bool HasAiSummary => AiSummary.Length > 0;
    public ObservableCollection<string> Changes { get; }
    public bool IsIdentical => Preview.IsIdentical;
    public bool HasChanges => !Preview.IsIdentical;
    public string ChangeCountText => Preview.Changes.Count == 1 ? "1 shipment would change" : $"{Preview.Changes.Count} shipments would change";
    public string OutcomeText => Preview.BlockingAfter == 0
        ? "No blocking issues in the alternative plan."
        : $"The alternative plan would have {Preview.BlockingAfter} blocking issue(s). You could still apply it and resolve them.";
    public string PinnedNote => "Your own changes are kept exactly as they are.";

    [RelayCommand] private void Apply() => _modal.Close(ModalOutcome.Primary, Preview);
    [RelayCommand] private void Discard() => _modal.Close(ModalOutcome.Secondary);
}
