# Context-Aware Suggestions with Syncfusion .NET MAUI AI AssistView

![Context-aware suggestions in .NET MAUI AI AssistView](context_aware_suggestions.gif)

## Overview

This sample connects Syncfusion `SfAIAssistView` to Azure OpenAI to display an answer and related follow-up suggestions for a user prompt. It demonstrates a conversational UI and service integration, not a complete learning application.

Here, **context-aware** means suggestions related to the current answer. The service does not send earlier conversation turns to the model.

## Key Features

- **Predefined starter prompts:** Four fixed Python prompts help users begin.
- **AI-generated follow-ups:** Suggestions returned with an answer appear horizontally beneath that response.
- **AssistView presentation:** Request and suggestion templates, built-in response actions, auto-scrolling, and a scroll-to-bottom button are enabled.

## Suggestions and Example

| Suggestion type | Source | Display |
| --- | --- | --- |
| Predefined | `LoadInitialSuggestions` supplies `Python Basics`, `Python Roadmap`, `Python Practice Projects`, and `Best Resources for Python`. No AI request generates these values. | Bound through the control's `Suggestions` property as starter prompts. |
| AI-generated | Azure OpenAI returns strings in the response's `suggestions` field. These are model output, not predefined or verified recommendations. | Attached to the individual answer through `AssistItemSuggestion`; they do not replace the starter collection. |

**Example:** Select the predefined **Python Basics** prompt. The following is an illustrative response in the intended JSON format, not a captured or guaranteed model response:

```json
{
  "answer": "Start with variables, basic types, conditionals, and loops.",
  "suggestions": [
    "Explain Python variables",
    "Show Python loops",
    "Practice Python conditionals",
    "Compare Python types"
  ]
}
```

The answer appears as an assistant message, with the suggestion strings beneath it. Selecting **Show Python loops** submits that text as a new prompt. Because earlier turns are not sent, explicit follow-ups like this are more useful than references such as “explain the second item.” Actual answers and suggestions vary.

## AI Workflow

1. The user selects a suggestion or enters a prompt. `SfAIAssistView` adds the request item and invokes `RequestCommand`.
2. The view model extracts nonblank prompt text and calls `ContextAwareAzureAIService`.
3. The service sends the system instruction and **only the current prompt** to the configured Azure OpenAI chat deployment.
4. The service attempts to deserialize the completion into an answer and suggestions. The view model adds the assistant item and attaches any returned suggestions.

## Response Contract and Parsing

`ContextSuggestionResponse` maps the JSON field `answer` to a string and `suggestions` to a list of strings. The system instruction asks for JSON only, exactly four related suggestions, fewer than four words per suggestion, and no repeated previous suggestions. These are **model instructions, not application-enforced guarantees**; the request does not configure a structured-output schema.

The service processes the first completion content item, extracts text from the first `{` through the last `}`, and uses `System.Text.Json` to deserialize it. It also attempts to strip Markdown fences when no object span is found. If no object is found or deserialization throws `JsonException`, the original model text becomes the answer without suggestions. An empty completion content collection produces an empty answer.

Deserialization is not suggestion validation. The view model checks whether the suggestion list is non-null and nonempty, then displays its entries without checking their count, word length, blank values, duplicates, or relevance. Valid JSON with missing fields, such as `{}`, can produce an empty answer and list rather than trigger the raw-text fallback.

## Implementation Limitations and Needed Corrections

The following issues remain in the implementation; the valid JSON example above and this documentation do not change runtime behavior.

| Area | Current implementation | Correction needed when updating the code |
| --- | --- | --- |
| System-prompt JSON | The example in `ContextAwareAzureAIService.SystemPrompt` contains a stray `Da` after `"suggestion3",`, making it invalid JSON. | Remove `Da` so the example is valid JSON, as in the response format above. |
| Suggestion validation | Count, length, content, and uniqueness rules are requested but not enforced. | Validate the returned answer and suggestion entries before display; do not treat successful deserialization as validation. |
| Timeout | The cancellation token is configured for **60 seconds**, but the cancellation response says **20 seconds**. | Align the displayed message with the configured 60-second interval. Cancellation is passed to the completion call, not applied to the entire method. |
| Conversation context | Every request creates a new message list containing only the system instruction and current prompt. Visible history and previous suggestions are not sent. | Include relevant prior turns and suggestion history if multi-turn references and non-repetition are required. These capabilities are not implemented. |

Other request exceptions are returned as `Error: {ex.Message}` and displayed in the conversation. This exposes exception details rather than a separate, sanitized user-facing error.

## Configuration and Credential Safety

The project targets .NET 10 MAUI: Android, iOS, Mac Catalyst, and Windows (the Windows target is added only on Windows). It requires the appropriate platform workload, NuGet dependencies including `Syncfusion.Maui.AIAssistView` and `Azure.AI.OpenAI`, and an Azure OpenAI resource with a chat deployment for live responses. No specific model or deployment is supplied.

`AIService/AzureBaseService.cs` currently defines these placeholder properties:

| Property | Purpose |
| --- | --- |
| `Endpoint` | Azure OpenAI resource endpoint. |
| `ApiKey` | Key passed to `AzureKeyCredential`. |
| `DeploymentName` | Chat deployment selected by the service. |

The sample does **not** load these values from environment variables or a secret store, and it does not use managed identity. The placeholders cannot provide live responses as supplied.

**Do not commit real API keys or distribute an Azure API key inside a client app.** Keeping a key out of Git alone does not protect it if it is embedded in the application. For a production adaptation, keep service credentials behind a protected backend rather than shipping them in the MAUI client. Such a backend and secure configuration loading are not implemented in this sample.

The app also registers a Syncfusion license in `App.xaml.cs`; that registration is separate from Azure authentication. Do not copy credential or license values into documentation.

## Application Structure

Paths below are relative to the `ContextAwareSuggestions` project directory.

| File | Responsibility |
| --- | --- |
| `Views/ContextAwareSuggestionsPage.xaml` | Binds `AssistItems`, `Suggestions`, and `RequestCommand`; defines request-item, starter-suggestion, and response-suggestion templates. |
| `ViewModel/ContextAwareSuggestionsViewModel.cs` | Loads predefined suggestions, handles requests, and adds answers with follow-up suggestions. |
| `AIService/ContextAwareAzureAIService.cs` | Builds messages, calls Azure OpenAI, parses output, and returns error text. |
| `AIService/AzureBaseService.cs` | Defines endpoint, API-key, and deployment placeholders and constructs the Azure client. |
| `AIService/ContextSuggestionResponse.cs` | Maps the `answer` and `suggestions` JSON fields. |
| `MauiProgram.cs` | Initializes Syncfusion and registers the service, view model, and page. |

## Responsible AI

The current prompt is transmitted to Azure OpenAI. Avoid confidential or personal information. Answers and follow-up suggestions are unverified model output; review factual or instructional advice against trusted sources before relying on it.

## Documentation

- [Syncfusion AI AssistView](https://help.syncfusion.com/maui/aiassistview/getting-started)
- [Syncfusion .NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements)
- [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/)
- [.NET MAUI](https://learn.microsoft.com/dotnet/maui/)
