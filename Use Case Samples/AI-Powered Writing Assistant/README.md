# AI-Powered Writing Assistant

![AI-Powered Writing Assistant demo](AIPoweredWritingAssistant.gif)

## Overview

AI-Powered Writing Assistant is a .NET MAUI rich-text editor with Azure OpenAI writing actions. It helps users rephrase, correct, elaborate, or shorten a draft, then apply the result to editable content.

Windows and Mac Catalyst show an assistant panel beside the editor. Android and iOS open the assistant on a dedicated page. Syncfusion controls provide the rich-text and chat interfaces.

## AI Capabilities

### Paraphraser and Tone Selection

Paraphraser first offers Humanize, Professional, Simple, and Academic tones. The selected tone is sent with the editor text. The prompt asks the model to preserve meaning, keep length close to the original, and return only revised text.

### Grammar, Elaborate, and Shorten

Grammar Checker limits changes to spelling, grammar, agreement, punctuation, pronouns, capitalization, and spacing. It preserves paragraph breaks and returns already-correct text unchanged. Elaborate requests up to about 30 percent more detail without new facts, examples, opinions, or entities. Shorten targets text about 20–40 percent shorter while preserving essential meaning, tone, and paragraph breaks.

### Request and Response Handling

The app strips HTML and sends the full editor text with one action prompt; earlier chat turns are not sent. Retry sends the editor's current content. Copy removes HTML tags and `&nbsp;`. Apply wraps plain text in paragraph HTML and replaces the editor content.

Credentials are checked with a startup test request. Failed or unvalidated requests return empty text, and provider errors are not shown in the chat.

## Key Features

### Rich-Text Editor

`SfRichTextEditor` lets users format text before and after AI processing. Its HTML content is bound to the view model.

### Assistant Experience

`SfAIAssistView` displays four writing actions as suggestions. An `SfComboBox` in the assistant header selects the same actions. Windows and Mac Catalyst use an inline side panel; Android and iOS use a full-page assistant with the same view model and chat history.

### Response Actions and Layout

Each response offers Copy, Retry, and Apply. Closing the assistant clears its chat. The assistant button is positioned at the top right on desktop and bottom right on mobile.

## AI Workflow

```text
Rich-Text Editor Content
             ↓
    AssistViewViewModel
             ↓
 Strip HTML and Build Prompt
             ↓
 Azure OpenAI through IChatClient
             ↓
  Display, Copy, Retry, or Apply
```

1. The user enters text and chooses an action or tone.
2. The view model extracts plain text and builds a prompt.
3. `AzureBaseService` sends it through `IChatClient`.
4. The response is shown in the assistant.
5. The user copies, retries, or applies it to the editor.

## AI Models and Services

### Provider and Services

The implementation uses Azure OpenAI through `AzureOpenAIClient` and `IChatClient`. `AzureBaseService` creates the client from an endpoint, key, and deployment. `AssistViewViewModel` builds action-specific prompts and handles response actions.

The project declares text and image deployment constants, but writing actions use only the text deployment. It does not read credentials from environment variables or secure storage.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `Views/MainPage` | Rich-text editor and desktop assistant panel. |
| `Views/AssistViewPage` | Mobile assistant page. |
| `ViewModel/AssistViewViewModel` | Prompt, response, and assistant state. |
| `Services/AzureBaseService` | Azure client setup and credential check. |
| `Services/IAzureAIService` | AI service contract. |

## Syncfusion Controls Used

- `SfRichTextEditor` — edits content and receives applied responses.
- `SfAIAssistView` — actions, chat, and response controls.
- `SfComboBox` — selects a writing action.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion AIAssistView, Core, Inputs, and RichTextEditor packages.
- Azure OpenAI endpoint, key, and text deployment.

### Supported Platforms

- Android: `net10.0-android`.
- iOS: `net10.0-ios`, on macOS.
- Mac Catalyst: `net10.0-maccatalyst`, on macOS.
- Windows: `net10.0-windows10.0.19041.0`, added on Windows hosts.

### Configure AI

Replace the placeholder constants in `Services/AzureBaseService.cs`:

| Constant | Purpose |
| --- | --- |
| `endpoint` | Azure OpenAI endpoint. |
| `deploymentName` | Text deployment. |
| `key` | Azure OpenAI API key. |

`imageDeploymentName` is declared but unused by text features. The app does not load secrets from environment variables or secure storage. Do not commit real credentials; use secure configuration when adapting the sample.

### Restore, Build, and Run

From `Use Case Samples/AI-Powered Writing Assistant/Sample/AIPoweredWritingAssistant`:

```text
dotnet restore AIPoweredWritingAssistant.csproj
dotnet build AIPoweredWritingAssistant.csproj -t:Run -f net10.0-android
```

Use the iOS or Mac Catalyst target on macOS, or the configured Windows target on Windows. Enter text, choose an action, then review the response before applying it.

### Project Structure

The project contains `Services/`, `ViewModel/`, `Views/`, `Helper/`, `Platforms/`, and `Resources/`, alongside `MauiProgram.cs` and app startup files.

### Troubleshooting and Documentation

- **Empty response:** Check credentials and network; request errors are not displayed.
- **Startup validation fails:** Replace endpoint, deployment, and key constants.
- **Layout differs:** Mobile uses a separate assistant page; desktop uses a side panel.

Documentation: [Syncfusion RichTextEditor](https://help.syncfusion.com/maui/rich-text-editor/getting-started), [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The full editor text is sent to Azure OpenAI. Do not submit confidential drafts or personal records to an unapproved deployment. Generated text may introduce errors or change meaning, so review every response before using it in published or consequential writing.

The prompts limit certain kinds of edits but cannot guarantee correctness. Keep an original draft and treat Apply as an editing aid, not approval of the model's output.

## Limitations

- Azure credentials are hard-coded and must be replaced for live use.
- Failed requests may appear as empty responses without provider details.
- The complete editor content is sent; selection-only edits are not implemented.
- Chat history is not persisted.
- Image deployment values are unused by writing features.
- There is no offline AI fallback.
