# Context-Aware Suggestions with Syncfusion .NET MAUI AI AssistView

![Context-aware suggestions in .NET MAUI AI AssistView](context_aware_suggestions.gif)

## Overview

This focused .NET MAUI sample demonstrates connecting Syncfusion `SfAIAssistView` to Azure OpenAI. A user sends a prompt, sees a generated answer, and can tap suggested follow-up questions displayed with that response.

The sample is about integrating one control with an AI service, not a complete learning application. It demonstrates the request command, response and suggestion templates, initial prompt suggestions, and built-in response actions.

## AI Capabilities

### Answer and Follow-Up Suggestions

The service sends the current user prompt with a system instruction asking Azure OpenAI for an answer and four short, related follow-up suggestions. It asks for JSON fields named `answer` and `suggestions`. Suggestions are placed below the response in a horizontal layout.

The service sends only the latest prompt; previous chat turns and earlier suggestions are not included. The model therefore cannot reliably avoid repeating suggestions from earlier responses.

### Initial Suggestions

Before the conversation starts, the app displays four fixed Python prompts: Python Basics, Python Roadmap, Python Practice Projects, and Best Resources for Python. These are sample UI values, not AI-generated recommendations.

### Response Parsing and Errors

The service attempts to extract a JSON object and deserialize it into `ContextSuggestionResponse`. If the result is not parseable, it displays the raw model text as the answer. It also returns empty content for an empty completion and an error message when a request fails.

## Key Features

### AssistView Interaction

`SfAIAssistView` owns the request bubble. Its `RequestCommand` extracts the prompt, calls the view model, and adds only the returned response, avoiding a duplicate user message.

### Suggestions and Actions

The control displays the four initial suggestions before chat and response-specific suggestions afterward. The sample defines separate templates for each. Built-in response actions are enabled for Like, Dislike, and Copy.

### Scrolling and Presentation

The AssistView scrolls to the latest request, can auto-scroll to the bottom, and displays a scroll-to-bottom button. A custom request-item template styles the user's prompt; response suggestions use a horizontal arrangement.

## AI Workflow

```text
Initial Python Prompt or User Request
                  ↓
             SfAIAssistView
                  ↓
          RequestCommand / ViewModel
                  ↓
       System Prompt + Current Prompt
                  ↓
           Azure OpenAI Chat
                  ↓
     Parse answer and suggestions JSON
                  ↓
       Response bubble + suggestion chips
```

## AI Models and Services

### Azure OpenAI

`ContextAwareAzureAIService` uses `AzureOpenAIClient` and `OpenAI.Chat`. It selects the chat deployment configured in the base service and makes one completion request per user prompt. The deployment is not fixed by the sample.

### Response Contract

| Field | Purpose |
| --- | --- |
| `answer` | Text shown as the assistant response. |
| `suggestions` | Follow-up prompt strings shown beneath the response. |

`ContextSuggestionResponse` maps these JSON fields to the view model. The prompt requests exactly four suggestions under four words each, but the code does not validate the returned count or word length.

### Application Structure

| Component | Purpose |
| --- | --- |
| `Views/ContextAwareSuggestionsPage.xaml` | Configures `SfAIAssistView`, bindings, actions, and templates. |
| `ViewModel/ContextAwareSuggestionsViewModel.cs` | Loads initial suggestions and handles requests. |
| `AIService/ContextAwareAzureAIService.cs` | Builds the prompt, calls Azure OpenAI, and parses the response. |
| `AIService/AzureBaseService.cs` | Holds the endpoint, API key, and deployment settings. |
| `AIService/ContextSuggestionResponse.cs` | Represents the answer and suggestions. |
| `MauiProgram.cs` | Registers the AI service and view model. |

## Syncfusion Controls Used

| Control or feature | Use in this sample |
| --- | --- |
| `SfAIAssistView` | Hosts prompts, responses, suggestions, and response actions. |
| `AssistItems` | Binds the conversation collection. |
| `Suggestions` | Binds the fixed initial prompt suggestions. |
| `RequestCommand` | Sends user requests to the view model. |
| `ResponseSuggestionTemplate` | Styles suggestions attached to an answer. |
| `SuggestionTemplate` | Styles initial suggestions. |
| `RequestItemTemplate` | Styles user prompt bubbles. |

## Getting Started

### Prerequisites

- .NET 10 SDK and the .NET MAUI workload for the target platform.
- NuGet access to the project packages, including `Syncfusion.Maui.AIAssistView` and `Azure.AI.OpenAI`.
- An Azure OpenAI resource and chat deployment for live responses.

The project also references `CommunityToolkit.Mvvm`, `Azure.Identity`, and `Newtonsoft.Json`. It does not reference the Syncfusion DataGrid package.

### Supported Platforms

| Platform | Target framework | Build host |
| --- | --- | --- |
| Android | `net10.0-android` | Android workload. |
| iOS | `net10.0-ios` | macOS with Apple toolchain. |
| Mac Catalyst | `net10.0-maccatalyst` | macOS with Apple toolchain. |
| Windows | `net10.0-windows10.0.19041.0` | Windows. |

### Configure Azure OpenAI

Set the following properties in `AIService/AzureBaseService.cs` for a local run:

| Property | Value to provide |
| --- | --- |
| `Endpoint` | Your Azure OpenAI resource endpoint. |
| `ApiKey` | Your Azure OpenAI API key. |
| `DeploymentName` | The chat deployment name in that resource. |

The current sample uses placeholder properties and does not load these values from environment variables. Do not commit real credentials; use secure configuration if adapting the sample for production.

### Restore, Build, and Run

From `AI Solutions/AIAssistView/Context Aware Suggestions`:

```text
dotnet restore ContextAwareSuggestions.slnx
dotnet build ContextAwareSuggestions/ContextAwareSuggestions.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows, or the iOS and Mac Catalyst targets on macOS. Run the app, select one of the Python suggestions or enter a prompt, and tap a response suggestion to continue.

The app registers a Syncfusion license in `App.xaml.cs`. Confirm that the registration is suitable for the sample; do not copy license values into this README.

### Troubleshooting and Documentation

- **Authentication or connection error:** Check the endpoint, key, deployment name, and network connection.
- **Raw text appears instead of suggestion chips:** The response may not contain JSON that can be deserialized.
- **Timeout message:** The request cancellation interval and displayed timeout text currently differ; see Limitations.
- **Build target unavailable:** iOS and Mac Catalyst require macOS; Windows requires Windows.

Documentation: [Syncfusion AI AssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion .NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The current prompt is sent to Azure OpenAI. Avoid confidential or personal information and review generated answers before relying on them. The sample does not retain prior conversation context in AI requests, so follow-up answers may not reflect earlier messages.

The generated suggestions are model output, not verified learning resources. Check factual or instructional advice against trusted sources.

## Limitations

- The service sends only the current prompt, not the visible conversation history.
- The prompt requests four suggestions, but count and word length are not validated.
- The sample JSON in the system prompt is malformed, which can make valid structured output less reliable.
- If JSON parsing fails, the response is shown as raw answer text and suggestions may be absent.
- The cancellation source is set to 60 seconds, while the timeout message says 20 seconds.
- Endpoint, key, and deployment are placeholder properties in source, not environment-based settings.
- The pre-chat suggestions are fixed Python examples.
