namespace ConflictDetector.Models;

public sealed class ConflictPairRow
{
    public string ReqA { get; init; } = string.Empty;
    public string ReqB { get; init; } = string.Empty;
    public string Status { get; init; } = "Conflict";
    public string Explanation { get; init; } = string.Empty;
    public string SuggestedResolution { get; init; } = string.Empty;
    public string ReqAText { get; init; } = string.Empty;
    public string ReqBText { get; init; } = string.Empty;
}
