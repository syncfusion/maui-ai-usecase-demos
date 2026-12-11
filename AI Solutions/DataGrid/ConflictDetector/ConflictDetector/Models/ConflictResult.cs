namespace ConflictDetector.Models;

public sealed class ConflictResult
{
    public string RequirementId { get; set; } = string.Empty;
    public string ConflictingRequirementId { get; set; } = string.Empty;
    public string Status { get; set; } = "Conflict";
    public string Explanation { get; set; } = string.Empty;
    public string SuggestedResolution { get; set; } = string.Empty;
}
