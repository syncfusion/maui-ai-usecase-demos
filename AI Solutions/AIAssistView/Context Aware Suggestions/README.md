# Context-Aware Suggestions with Syncfusion .NET MAUI AI AssistView

![Context-aware suggestions in .NET MAUI AI AssistView](context_aware_suggestions.gif)

## Overview

This sample connects Syncfusion `SfAIAssistView` to Azure OpenAI. It displays a Python-related answer and follow-up suggestions for a user prompt. It demonstrates a conversational UI and Azure integration, not a complete learning application.

## AI Capabilities

The sample provides four predefined Python starter prompts and model-generated follow-up suggestions. A selected prompt or typed question invokes Azure OpenAI, and the response is parsed into an answer and suggestions. The app does not use a structured-output schema or verify model-generated terms.

## Key Features

### Starter Prompts

`LoadInitialSuggestions` supplies these fixed prompts:

- Python Basics
- Python Roadmap
- Python Practice Projects
- Best Resources for Python

These values are local sample data and do not require an AI request.

### Follow-Up Suggestions

The Azure response can include strings in a `suggestions` field. The view model attaches these strings to the assistant answer through `AssistItemSuggestion`; they do not replace the starter prompts.

Selecting a follow-up sends that text as a new prompt. Conversation history is not sent.

### AI AssistView Presentation

The sample uses request and response templates, suggestion templates, response actions, auto-scrolling, and a scroll-to-bottom button.

## AI Workflow

1. The user selects or enters a prompt.
2. `SfAIAssistView` invokes `RequestCommand`.
3. The view model extracts nonblank text and calls `ContextAwareAzureAIService`.
4. The service sends the system instruction and only the current prompt to Azure OpenAI.
5. The service parses the response and the view model adds the assistant answer.

## Example Response

Selecting **Python Basics** may produce a response in this format:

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

This is illustrative, not a guaranteed model result.

## AI Models and Services

`ContextAwareAzureAIService` uses Microsoft `Azure.AI.OpenAI` to call a configured Azure OpenAI deployment. `AzureBaseService` supplies the endpoint, API key, and deployment name.

The system instruction requests JSON-only output, an answer, exactly four related suggestions, fewer than four words per suggestion, and no repeated previous suggestions. These are prompt instructions, not enforced guarantees.

`ContextSuggestionResponse` maps `answer` to a string and `suggestions` to a list of strings. The service processes the first completion content item, extracts text from the first `{` through the last `}`, and deserializes it with `System.Text.Json`. Markdown fences are removed when no object span is found.

If no object is found or deserialization throws `JsonException`, the original model text becomes the answer without suggestions. An empty completion collection produces an empty answer. The view model checks only whether the suggestion list is non-null and nonempty; it does not validate count, length, blanks, duplicates, or relevance.

## Integrating Azure AI

For the Azure OpenAI prerequisites (resource, chat deployment, endpoint, and API key) and the configuration steps, see [Prerequisites](#prerequisites) and [Configure the AI Service](#configure-the-ai-service). This section covers only the integration code.

### GetResultsFromAI

`GetResultsFromAI` in `AIService/ContextAwareAzureAIService.cs` is the only method that communicates with Azure OpenAI. It:

1. Creates an `AzureOpenAIClient` through `CreateClient()` and gets a chat client for `DeploymentName`.
2. Sends the system instruction and the current prompt as chat messages.
3. Cancels the completion call after 60 seconds.
4. Extracts the JSON object from the first completion item and deserializes it into `ContextSuggestionResponse`.
5. Returns the raw model text as the answer when no JSON can be parsed, and returns an error answer when an exception is thrown.

```csharp
public async Task<ContextSuggestionResponse?>GetResultsFromAI(string prompt)
{
    try
    {
        var client = CreateClient();

        ChatClient chatClient = client.GetChatClient(DeploymentName);

        var messages = new List<ChatMessage>()
                       {
                           new SystemChatMessage(SystemPrompt),
                           new UserChatMessage(prompt)
                       };

        // Add timeout to prevent indefinite hanging
        using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(60));

        ChatCompletion completion = await chatClient.CompleteChatAsync(messages, cancellationToken: cts.Token);

        if (completion == null || completion.Content == null || completion.Content.Count == 0)
        {
            return new ContextSuggestionResponse
            {
                Answer = string.Empty
            };
        }

        string result = completion.Content[0].Text ?? string.Empty;

        // The model should return JSON only, but sometimes it wraps the JSON
        // in markdown code fences or extra text. Try to extract a JSON
        // object from the response before deserializing.
        string json = string.Empty;

        int firstBrace = result.IndexOf('{');
        int lastBrace = result.LastIndexOf('}');

        if (firstBrace >= 0 && lastBrace > firstBrace)
        {
            json = result.Substring(firstBrace, lastBrace - firstBrace + 1);
        }
        else
        {
            // Fallback: strip common markdown fences and try again
            var stripped = result.Replace("```json", "", StringComparison.OrdinalIgnoreCase).Replace("```", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

            firstBrace = stripped.IndexOf('{');
            lastBrace = stripped.LastIndexOf('}');

            if (firstBrace >= 0 && lastBrace > firstBrace)
            {
                json = stripped.Substring(firstBrace, lastBrace - firstBrace + 1);
            }
            else
            {
                // Nothing parseable found — return the raw text as Answer so UI shows something.
                return new ContextSuggestionResponse
                {
                    Answer = result
                };
            }
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ContextSuggestionResponse>(json);
            return parsed;
        }
        catch (JsonException)
        {
            // If deserialization fails, log the problem and return the raw text as Answer.
            return new ContextSuggestionResponse
            {
                Answer = result
            };
        }
    }
    catch (OperationCanceledException)
    {
        return new ContextSuggestionResponse
        {
            Answer = $"Request timed out after 20 seconds. Check your internet connection and Azure endpoint configuration."
        };
    }
    catch (Exception ex)
    {

        // Surface exception message to UI so user sees an error instead of a silent failure
        return new ContextSuggestionResponse
        {
            Answer = $"Error: {ex.Message}"
        };
    }
}
```

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfAIAssistView` | Displays conversation items, starter prompts, follow-up suggestions, actions, and scroll controls. |

The page layout uses standard .NET MAUI controls.

## Getting Started

### Prerequisites

- .NET 10 SDK and the .NET MAUI workload.
- An Azure OpenAI resource and chat deployment.
- NuGet package restore access.
- A valid Syncfusion license where required.

It targets Android, iOS, Mac Catalyst, and Windows on Windows hosts.

### Configure the AI Service

Replace the placeholders in `AIService/AzureBaseService.cs`:

| Property | Purpose |
| --- | --- |
| `Endpoint` | Azure OpenAI resource endpoint. |
| `ApiKey` | Key passed to `AzureKeyCredential`. |
| `DeploymentName` | Chat deployment selected by the service. |

The values are placeholders. The sample does not load environment variables or secrets or use managed identity.

**Do not commit real API keys or distribute a production key in a client application.** Put credentials behind a protected backend for a production adaptation.

The app also registers a Syncfusion license in `App.xaml.cs`. License registration is separate from Azure authentication.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/AIAssistView/Context Aware Suggestions/ContextAwareSuggestions/ContextAwareSuggestions.csproj"
dotnet build "AI Solutions/AIAssistView/Context Aware Suggestions/ContextAwareSuggestions/ContextAwareSuggestions.csproj" -f net10.0-android
```

Replace `net10.0-android` with `net10.0-ios`, `net10.0-maccatalyst`, or `net10.0-windows10.0.19041.0` for another target.

Launch the app on a device or emulator, select a starter prompt or enter a prompt, and choose a returned follow-up.

### Project Structure

| Path | Purpose |
| --- | --- |
| `Views/ContextAwareSuggestionsPage.xaml` | Binds assist items and suggestions; defines item templates. |
| `ViewModel/ContextAwareSuggestionsViewModel.cs` | Loads starter prompts and handles requests. |
| `AIService/ContextAwareAzureAIService.cs` | Builds messages, calls Azure OpenAI, and parses output. |
| `AIService/AzureBaseService.cs` | Defines service placeholders and the Azure client. |
| `AIService/ContextSuggestionResponse.cs` | Maps the JSON answer and suggestion fields. |
| `MauiProgram.cs` | Initializes Syncfusion and registers services. |

If a request fails, verify the endpoint, API key, deployment name, Azure access, and network connectivity. Exceptions are returned as `Error: {ex.Message}` and displayed in the conversation.

## Responsible AI

The current prompt is sent to Azure OpenAI. Avoid confidential or personal information. Answers and suggestions are unverified model output; review advice against trusted sources.

## Limitations

- The system-prompt JSON example contains a stray `Da`, making that example invalid.
- Returned suggestions are not validated or checked for duplicates and relevance.
- The timeout is configured for 60 seconds, but the cancellation message says 20 seconds.
- Cancellation applies to the completion call, not the entire service method.
- Every request contains only the system instruction and current prompt.
- Conversation history and previous suggestions are not sent.
- Malformed or partial JSON can return an empty answer or raw model text.
- Request exceptions expose exception details in the UI.
- There is no protected backend, managed identity, persistent history, or multi-turn memory.

See [Syncfusion AI AssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/) for additional documentation.
