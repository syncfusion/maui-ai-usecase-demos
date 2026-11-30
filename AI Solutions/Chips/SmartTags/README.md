# AI Tag Generator with .NET MAUI Chips

## Demo GIF

![AI tag generator with Syncfusion Chips](SmartAITag.gif)

## Overview

This sample demonstrates creating short tags from a text description and displaying them as Syncfusion chip items. A user describes a software feature or content idea, requests tags, and reviews the accepted labels in a wrapping layout.

It is a focused integration demo, not a general-purpose content management system. The app uses Azure OpenAI to suggest labels from a fixed vocabulary, then filters the response locally so only known chip names are shown.

## AI Capabilities

### Vocabulary-Based Suggestions

The system prompt asks the model to identify relevant labels from a curated vocabulary covering areas such as security, interface design, data, communication, payments, and analytics. It requests one tag per line, ordered by relevance, without bullets or explanations.

### Local Result Validation

The view model compares each returned line with the vocabulary without regard to case, converts recognized labels to their canonical spelling, removes duplicates, and displays at most 12. This filtering limits unexpected labels; it does not prove that the model's chosen tags accurately describe the input.

## Key Features

- Enter a natural-language description and select **Generate tags**.
- Display a loading state while the request is in progress.
- Show an error message when the service call fails.
- Wrap chip labels across multiple rows.
- Clear the query and results or dismiss an error.
- Animate accepted tags into the result area.

The chip list is cleared before a new request. An empty or unrecognized completion can leave the result area without tags; the app does not generate additional suggestions locally.

## AI Workflow

```text
Feature or content description
              ↓
       Azure OpenAI request
              ↓
 Vocabulary-constrained tag text
              ↓
Parse, canonicalize, deduplicate
              ↓
      Keep up to 12 tags
              ↓
       Wrapping chip group
```

The page passes the description to the view model. The AI service returns plain text; the view model splits it into lines and rejects entries that are not in the shared vocabulary. The view then adds the accepted tags to the displayed collection.

## AI Models and Services

`AzureOpenAITagService` uses the Azure OpenAI SDK (`Azure.AI.OpenAI` 2.1.0) to create a chat client for the configured deployment and call `CompleteChatAsync`. The request contains a fixed system prompt and the current user description. It does not maintain a prior conversation.

The model is asked for all relevant vocabulary tags, but the client limits displayed output to 12. The model's output is not a classification guarantee; users should check the tags before using them as metadata.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfChipGroup` | Displays accepted tags as action-style chips in a wrapping `FlexLayout`. |
| `SfTextInputLayout` | Contains the multiline description editor and its hint. |

The page also uses standard MAUI buttons, labels, borders, and an activity indicator for actions and status.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for the target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Azure.AI.OpenAI` and `Syncfusion.Maui.Core`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android` by default, adds `net10.0-ios` and `net10.0-maccatalyst` on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. iOS and Mac Catalyst require a supported Apple build host and workloads.

### Configure Azure OpenAI

Set the endpoint, deployment name, and API key in `SmartAITags/SmartAITags/AIService/AzureOpenAITagService.cs`. These are source placeholders; the sample does not read them from environment variables. Use a local-only development value and never commit a real key. Because a packaged client can expose its credentials, use a secured backend for production.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Chips/SmartTags/SmartAITags/SmartAITags.csproj"
dotnet build "AI Solutions/Chips/SmartTags/SmartAITags/SmartAITags.csproj" -f net10.0-android
```

For iOS or Mac Catalyst, build on macOS and select the corresponding target framework. On Windows, use the Windows target. Launch the app from Visual Studio or VS Code, enter a short feature description, and select **Generate tags**.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `SmartAITags/SmartAITags/AIService/` | Azure OpenAI service and interface. |
| `SmartAITags/SmartAITags/Model/` | Tag item model. |
| `SmartAITags/SmartAITags/View/` | Input, result states, and chip templates. |
| `SmartAITags/SmartAITags/ViewModel/` | Request lifecycle, validation, and tag collection. |

For a 401 error, confirm that the key belongs to the resource at the configured endpoint. For a 404, check the deployment name. Build failures may also result from missing MAUI workloads or a long repository path. See [Syncfusion Chips](https://help.syncfusion.com/maui/chips/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The description is sent to Azure OpenAI. Do not submit confidential feature plans, personal information, or secrets. Tag suggestions can be incomplete or misleading; review labels before storing, publishing, or using them for access, compliance, or security decisions.

## Limitations

- Results are limited to the vocabulary embedded in the sample; an appropriate new tag cannot be generated.
- The AI may choose irrelevant vocabulary entries, even though unknown entries are removed.
- The displayed list is capped at 12, regardless of how many tags the model returns.
- The vocabulary and prompt are maintained in source code.
- The client contains credential placeholders and has no secure runtime configuration.
- Tags and descriptions are not saved to a backend or shared across sessions.
