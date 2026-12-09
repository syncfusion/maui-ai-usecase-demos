namespace AIDispatchLoadPlanner.Services;

public enum ModalPresentation { None, Dialog, BottomSheet }

public enum ModalOutcome { Primary, Secondary, Dismissed }

public sealed record ModalResult(ModalOutcome Outcome, object? Value = null);

/// <summary>What to show. <see cref="Content"/> is a content ViewModel, resolved to a view by the host.</summary>
public sealed class ModalRequest
{
    public required string Title { get; init; }
    public required object Content { get; init; }
    public string? PrimaryText { get; init; }
    public string? SecondaryText { get; init; }
}

/// <summary>
/// One modal at a time. The same request is shown as a centered dialog on desktop and as a bottom sheet
/// on mobile; the content ViewModel does not know which.
/// </summary>
public sealed class ModalService
{
    private readonly LayoutService _layout;
    private TaskCompletionSource<ModalResult>? _pending;

    public ModalService(LayoutService layout)
    {
        _layout = layout;
        _layout.LayoutChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public ModalRequest? Current { get; private set; }

    public ModalPresentation Presentation =>
        Current is null ? ModalPresentation.None
        : _layout.IsDesktopLayout ? ModalPresentation.Dialog : ModalPresentation.BottomSheet;

    public event EventHandler? Changed;

    /// <summary>Shows a modal and completes when it is closed. A modal already open is dismissed first.</summary>
    public Task<ModalResult> ShowAsync(ModalRequest request)
    {
        Complete(new ModalResult(ModalOutcome.Dismissed));
        var tcs = new TaskCompletionSource<ModalResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = tcs;
        Current = request;
        Changed?.Invoke(this, EventArgs.Empty);
        return tcs.Task;
    }

    public void Close(ModalOutcome outcome, object? value = null)
    {
        if (Current is null) return;
        Complete(new ModalResult(outcome, value));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Complete(ModalResult result)
    {
        var pending = _pending;
        _pending = null;
        Current = null;
        pending?.TrySetResult(result);
    }
}
