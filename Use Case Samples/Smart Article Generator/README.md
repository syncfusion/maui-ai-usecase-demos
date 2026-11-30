# Smart Article Generator

![Smart Article Generator demo](SmartArticleGenerator.gif)

## Overview

Smart Article Generator is a .NET MAUI article workspace that turns a topic into a Markdown draft and extracts source links. Users can review the article and manage sources in the same workspace.

The app combines a chat prompt, article viewer, and source panel. Desktop uses a side-by-side layout; mobile opens the assistant as an overlay.

## AI Capabilities

### Article Generation

The app wraps the user's topic in a prompt that requests GitHub-flavored Markdown, an `## Title`, headings, paragraphs, lists, and code fences where useful. It asks for roughly 2,000–4,000 words and a References section with three to six Markdown links.

Microsoft Semantic Kernel sends the prompt to Azure OpenAI. The article response replaces the previous draft. Session history keeps only user prompts; when it exceeds five messages, the two oldest are removed. Model replies are not added to that history.

### Source Extraction

`ResponseParserService` extracts Markdown links and HTML anchors, removes duplicate URLs, and keeps up to five. Untitled links use the host name. Sources are rebuilt after each valid response. If no links are present, local shortcuts named `Article: <topic>` and up to four `Deep Dive: <keyword>` items open Google searches. Their source types are chosen from a fixed list, and they are not verified references.

### Offline Fallback

If a live request fails or credentials are placeholders, the app returns seeded HTML only for four exact prompts (case-insensitive): team collaboration, time management, engaging blog posts, or Syncfusion MAUI ListView. Other prompts show a connection message and clear sources. Fallback articles are not live AI output.

## Key Features

### Article Workspace

`MainPage` shows an Article Draft, Article Sources panel, and assistant. On Windows and Mac Catalyst, the chat occupies a side panel. On Android and iOS, a floating button opens a full-screen overlay.

### Draft and Sources

`SfMarkdownViewer` renders the latest article. Source cards display title, relevance, type, URL, and a short description. Extracted links receive descending relevance scores starting at 88. Tapping a URL opens the system browser; a missing scheme is prefixed with HTTPS. Users can delete sources or add a custom source with a required title and URL. Custom sources are marked `Custom` with 100% relevance; adding one requires a generated article.

The viewer height is 600 on Windows, Mac Catalyst, and iOS, and 560 with scrolling on Android.

## AI Workflow

```text
Topic
  ↓
ArticleViewModel Prompt
  ↓
Semantic Kernel / Azure OpenAI
  ↓
Markdown Article
  ↓
ResponseParserService
  ↓
Draft and Extracted Sources
```

## AI Models and Services

### Provider and Fallback

Azure OpenAI is accessed through Microsoft Semantic Kernel and `AzureAIService`. `AzureBaseService` configures credentials and HTTP handling. The app does not use a second AI call to verify source links.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MainPage`, `ChatView` | Workspace and article draft. |
| `ArticleViewModel` | Topic prompt and article state. |
| `AzureBaseService`, `AzureAIService` | Azure and Semantic Kernel setup. |
| `ResponseParserService` | Article sections and source extraction. |
| `ResourcesService`, `ResourceItem` | In-memory source collection. |

## Syncfusion Controls Used

- `SfAIAssistView` — topic input and chat.
- `SfMarkdownViewer` — generated article.
- `SfChipGroup` — source cards.
- `SfShimmer` — loading presentation.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion AIAssistView, MarkdownViewer, and Core packages.
- Microsoft Semantic Kernel.
- Azure OpenAI credentials for live article generation.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI

Replace the placeholder constants in `Services/AzureBaseService.cs`:

| Constant | Purpose |
| --- | --- |
| `endpoint` | Azure OpenAI endpoint. |
| `deploymentName` | Chat deployment. |
| `imageDeploymentName` | Declared and checked, but not used for article generation. |
| `key` | Azure OpenAI API key. |

Android certificate handling also refers to the configured endpoint host. Credentials are not read from environment variables or secure storage. Do not commit real keys.

### Restore, Build, and Run

From `Use Case Samples/Smart Article Generator/Sample/SmartArticleGenerator`:

```text
dotnet restore SmartArticleGenerator.csproj
dotnet build SmartArticleGenerator.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows; iOS and Mac Catalyst require macOS. Enter a topic and review both the draft and extracted links.

### Project Structure

`SmartArticleGenerator/` contains `Models/`, `Services/`, `ViewModels/`, `Views/`, `Converters/`, `Platforms/`, and `Resources/`.

### Troubleshooting and Documentation

- **Offline response appears:** Check whether credential placeholders remain or the live request failed.
- **No sources appear:** The reply may contain no supported Markdown or HTML links.
- **Build fails:** Restore packages and check the platform workload.

Documentation: [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion MarkdownViewer](https://help.syncfusion.com/maui/markdownviewer/overview), [Microsoft Semantic Kernel](https://learn.microsoft.com/semantic-kernel/overview/), and [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/).

## Responsible AI Considerations

Topics and prompts are sent to Azure OpenAI in live mode. Do not include confidential research or personal data. Generated facts and references can be incorrect or outdated; verify every citation and claim before publication.

Search shortcuts and seeded fallback articles are demonstration content, not verified evidence. The app extracts links but does not check whether a page supports the article's claims.

## Limitations

- Live generation requires valid Azure credentials.
- Offline article generation works only for four built-in prompts.
- Source extraction supports Markdown links and HTML anchors only.
- At most five extracted links are shown.
- Source links are not verified by a second AI call or external search.
- Chat history keeps user prompts only and is limited to five messages.
- Drafts and source collections are not persisted.
