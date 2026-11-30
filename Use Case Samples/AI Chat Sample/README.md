# AI Chat Sample

![AI Chat Sample demo](AIChatSample.gif)

## Overview

AI Chat Sample is a .NET MAUI multi-agent chat workspace. Users can switch between assistants, draft and configure agents, search recent conversations, and explore a sample image library. The project demonstrates how Syncfusion controls can support a responsive chat experience across Android, iOS, Mac Catalyst, and Windows.

## AI Capabilities

### Agent-Based Chat

The active agent's instructions and the latest user message are sent to Azure OpenAI. Earlier chat messages are not included. Replies are parsed as an answer with optional suggestions; plain text or invalid JSON is displayed as the answer. An image attachment contributes only its file name to the prompt; image bytes are not sent.

### AI-Drafted Agents

Users can describe an assistant on the New Agent page. Azure OpenAI returns a name, description, and instructions. The draft fills the Configure Agent form, where users can edit it before saving. The Configure page also supports prompting inline. Empty or unusable drafts produce a message instead.

### Mock Responses and Errors

If Azure settings are missing or the endpoint is not HTTPS, `MockAIService` is used. It returns a marked-up repeat of the prompt, fixed suggestions, and a simple agent draft. Live requests time out after the configured interval, 100 seconds by default. Azure errors appear in chat; cancelled requests add no response.

## Key Features

### Chat and Navigation

The drawer links to New Chat, Search, Library, agents, recent chats, and Profile. It can collapse to an icon strip; on Android the collapsed drawer is hidden. The chat includes starter prompts, an agent selector, a loading state, and an input editor with attach, microphone, and send actions.

### Agents and Conversations

Users can start from templates, configure instructions and descriptions, preview an agent, and create it after entering a unique name and instructions. A logo editor offers built-in icons and colors or image upload. Chats are created on the first prompt, titled from that prompt, sorted by activity, searchable by title, and can be copied, opened, or deleted.

### Profile and Layout

The profile validates a required display name and an email containing `@`. The library displays sample images. Light and dark themes follow the device. Agent, profile, and chat data are held in memory and reset on restart.

Voice recognition uses native Windows dictation. Other platforms, or Windows when recognition fails, show a text dialog. Image attachments accept PNG, JPG, JPEG, or SVG files, but only their file names are sent.

## AI Workflow

```text
User Prompt + Active Agent Instructions
                    ↓
         AIMainLayoutViewModel
                    ↓
                IAIService
             ↙             ↘
 AzureOpenAIService     MockAIService
             ↘             ↙
     Answer and Optional Suggestions
                    ↓
             Chat Session UI
```

1. The user selects an agent and enters a prompt.
2. The view model sends the active agent instructions and latest prompt to `IAIService`.
3. The Azure or mock implementation returns a reply.
4. The response is parsed and displayed in the active chat.

## AI Models and Services

### Provider and Response Handling

Live chat and agent drafting use Azure OpenAI through `AzureOpenAIService`. The deployment is configured rather than hard-coded. `MockAIService` supports offline demonstrations, and `IAIService` provides the shared interface. `ContextSuggestionResponse` represents an answer and optional suggestions.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `Views/` | Chat, agent, library, profile, search, and navigation pages. |
| `ViewModel/` | Chat layout, suggestions, agent setup, and library state. |
| `Models/` | Agent, chat session, profile, navigation, and library data. |
| `Services/` | Chat, agent, and in-memory data services. |
| `AIService/` | Azure and mock AI implementations and response models. |

Only the active agent instructions and latest user message are sent. The chat service does not send earlier turns, attachment contents, or external data.

## Syncfusion Controls Used

- `SfAIAssistView` — chat, suggestions, and response loading.
- `SfListView` — navigation, agents, recent chats, and image library.
- `SfExpander` — agent and recent-chat groups.
- `SfPopup` — dialogs and action menus.
- `SfChipGroup` — agent configuration modes.
- `SfAvatarView` — agent and profile avatars.
- `SfButton` and `SfTextInputLayout` — actions, search, and agent fields.

## Getting Started

### Prerequisites

- .NET 10 SDK and the MAUI workload for the target platform.
- NuGet access to packages referenced by `AIChatSample.csproj`.
- Azure OpenAI credentials for live responses; otherwise the mock service is used.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: `net10.0-ios` and `net10.0-maccatalyst` on macOS; not available when building on Linux.
- Windows: `net10.0-windows10.0.19041.0` on Windows.

### Configure AI

Set environment variables before launching:

| Variable | Purpose |
| --- | --- |
| `AZURE_OPENAI_ENDPOINT` | HTTPS Azure OpenAI endpoint. |
| `AZURE_OPENAI_KEY` | API key. |
| `AZURE_OPENAI_DEPLOYMENT` | Chat deployment name. |
| `AZURE_OPENAI_TIMEOUT_SECONDS` | Optional timeout; defaults to 100 seconds. |

All three Azure values are required for live responses. Do not commit credentials.

`App.xaml.cs` also registers a Syncfusion license placeholder. Replace it with a valid license through a secure local setup; do not commit a real key.

### Restore, Build, and Run

From `Use Case Samples/AI Chat Sample/AIChatSample`:

```text
dotnet restore AIChatSample/AIChatSample.csproj
dotnet build AIChatSample/AIChatSample.csproj -t:Run -f net10.0-android
```

Use the platform target listed above to build another target. After launch, select or create an agent, send a prompt, and compare live and mock behavior.

### Project Structure

The project contains `AIService/`, `Controls/`, `Models/`, `Services/`, `ViewModel/`, and `Views/`, with shared platform, style, theme, and resource folders under `AIChatSample/`.

### Troubleshooting and Documentation

- **Mock service appears:** Check endpoint, key, deployment, and HTTPS.
- **Azure request times out:** Check network access or adjust the timeout variable.
- **Chat resets:** Sessions and agents are in-memory demo data.

Documentation: [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Live prompts and agent instructions are sent to Azure OpenAI. Avoid confidential or personal information unless the deployment's data policy allows it. Agent instructions can produce biased or overconfident answers; review responses and drafts before relying on or saving them.

The mock service is demonstration behavior, not an AI model. The app keeps data in memory, but it does not provide an audit trail. Use an approved credential and data-handling approach before adapting the sample for production.

## Limitations

- Live responses require valid Azure OpenAI configuration.
- Only the current prompt and active agent instructions are sent.
- Attachments send file names, not image data.
- Voice recognition is native only on Windows; other platforms use a text dialog.
- Chats, agents, profiles, and library state are not persisted.
- Mock responses do not perform AI reasoning.
- The project is a sample, not a production chat service.
