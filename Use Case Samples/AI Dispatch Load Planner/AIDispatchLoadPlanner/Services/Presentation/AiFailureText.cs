using AIDispatchLoadPlanner.Services.Ai;

namespace AIDispatchLoadPlanner.Services.Presentation;

/// <summary>User-facing wording for AI failures. Always says what was preserved; never shows partial AI output.</summary>
public static class AiFailureText
{
    public static (string Title, string Message, string Detail) Describe(AiFailure failure, string preserved)
    {
        var detail = failure.Kind == AiFailureKind.InvalidResponse ? failure.Message : "";
        var (title, message) = failure.Kind switch
        {
            AiFailureKind.MissingCredentials => ("AI credentials are not configured",
                $"Add your AI endpoint, key and deployment to continue. {preserved}"),
            AiFailureKind.NetworkError => ("Couldn't reach the planning service",
                $"Check your connection and retry. {preserved}"),
            AiFailureKind.Timeout => ("The planning service timed out",
                $"The request took too long. Retry when you are ready. {preserved}"),
            AiFailureKind.HttpError => ("The planning service returned an error" + (failure.HttpStatus is { } s ? $" ({s})" : ""),
                $"Retry, or check the AI configuration. {preserved}"),
            _ => ("The suggested plan was rejected",
                $"The response did not pass validation, so it was discarded. Retry to ask again. {preserved}")
        };
        return (title, message, detail);
    }
}
