namespace AIDispatchLoadPlanner.ViewModels.Approved;

/// <summary>A plain confirmation message. The dialog footer supplies the Confirm and Cancel buttons.</summary>
public sealed class ConfirmationViewModel
{
    public ConfirmationViewModel(string message, string? detail = null)
    {
        Message = message;
        Detail = detail ?? "";
    }

    public string Message { get; }
    public string Detail { get; }
    public bool HasDetail => Detail.Length > 0;
}
