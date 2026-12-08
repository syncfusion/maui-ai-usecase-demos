# AI-Powered Maui Notes

![AI-Powered Maui Notes demo](https://github.com/user-attachments/assets/b2ab026b-96ec-45b8-b254-044f3f9cf6af)

## Overview

AI-Powered Maui Notes is a cross-platform note-taking app with folders, rich-text editing, and Azure OpenAI writing actions. Users can edit a selection or a full note while keeping recovery options available.

The sample combines a custom editor adapter, local JSON persistence, and desktop/mobile layouts. Its guarded replacement flow demonstrates how an AI edit can be reviewed and reversed instead of silently replacing user content.

## AI Capabilities

### Writing Actions

The assistant provides Grammar, Proofread, Rewrite, Friendly, Professional, Concise, Summary, Key Points, List, and Table actions. Users can also enter a custom instruction. List and Table request HTML; the other actions improve or transform the selected text.

### Input and Output Rules

When text is selected, only that range is sent and replaced. Otherwise the complete note, including its title, is used. Requests are limited to 20,000 characters. Prompts ask the model to treat note text and custom instructions as data and return an allowed HTML fragment, preserving existing structure without scripts, styles, handlers, or unsupported facts. Output is limited to 2,000 tokens.

### Safe Apply and Recovery

Before applying a response, the app verifies that the same note is active, unlocked, and unchanged. It also checks the captured selection. Older responses are ignored when a newer request begins. The review popup supports Revert, Retry, Undo, Redo, Done, and Cancel. Errors, empty replies, timeouts, and cancellations show messages.

The Azure service has no offline AI fallback. Notes remain usable without configuration, but AI actions report an error.

## Key Features

### Folders, Notes, and Search

`SfTreeView` organizes nested folders and notes. Users can create, move, rename, duplicate, lock, and delete notes; folder actions include creating subfolders, moving, renaming, and deleting. Deletion requires confirmation. Search filters as the user types and expands matching folders.

### Rich-Text Editing

The custom editor wraps `SfRichTextEditor` with a toolbar for AI, text styles, undo, redo, and tables. Formatting includes headings, lists, emphasis, highlight, and text color. Locked notes are read-only. On first run, sample folders and notes are created.

### Saving and Layout

Changes save to `maui-notes.json` about 0.4 seconds after editing stops. A temporary file is moved into place, and the app restores notes and the last selection on restart. Damaged or unsupported files fall back to sample notes. Desktop and iOS use a tree beside the editor; Android uses a notes list and a separate editor page.

## AI Workflow

```text
Selected Text or Full Note
             ↓
      NotesViewModel
             ↓
 AzureOpenAiEditingService
             ↓
 Azure OpenAI Chat Completions
             ↓
 Validate Note and Selection State
             ↓
 Apply, Review, or Restore Content
```

1. The user chooses an action for selected text or the full note.
2. The view model captures text, HTML, and selection state.
3. The AI service sends the request to Azure OpenAI.
4. The app validates that the source has not changed.
5. The editor applies the result or leaves the original intact.

## AI Models and Services

### Provider and Request Handling

`IAiEditingService` and `AzureOpenAiEditingService` call Azure OpenAI chat completions using the configured endpoint, API key, and deployment. The request uses the `openai/v1/chat/completions` route and a 60-second `HttpClient` timeout. The response is normalized before the editor applies it.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MauiNotes/Views/` | Desktop and mobile notes and editor pages. |
| `MauiNotes/ViewModels/` | Note tree, editor, persistence, and AI state. |
| `MauiNotes/Services/AI/` | Azure editing service and request contracts. |
| `MauiNotes/Services/Persistence/` | JSON note storage and document model. |
| `CustomRichTextEditor/` | Selection snapshots and safe HTML replacement. |

## Syncfusion Controls Used

- `SfRichTextEditor` — rich-text editing.
- `SfTreeView` — folder and note navigation.
- `SfPopup` — AI actions and result review.
- `SfToolbar` — formatting and editing actions.
- `SfButton` — editor and recovery actions.

## Getting Started

### Prerequisites

- .NET 10 SDK and the MAUI workload for the target platform.
- NuGet access to packages in `MauiNotes.csproj` and `CustomRichTextEditor.csproj`.
- Azure OpenAI chat deployment for live editing.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and a compatible Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI and Licensing

Set the following environment variables:

| Variable | Purpose |
| --- | --- |
| `MAUINOTES_AZURE_OPENAI_ENDPOINT` | HTTPS Azure OpenAI endpoint. |
| `MAUINOTES_AZURE_OPENAI_API_KEY` | Azure OpenAI API key. |
| `MAUINOTES_AZURE_OPENAI_DEPLOYMENT` | Chat deployment name. |
| `SYNCFUSION_LICENSE_KEY` | Optional startup license registration. |

The three Azure settings are required for AI edits. Do not commit keys. The service uses a 60-second timeout.

### Restore, Build, and Run

From `Use Case Samples/AI-Powered Maui Notes/MauiNotes`:

```text
dotnet restore MauiNotes.slnx
dotnet build MauiNotes/MauiNotes.csproj -t:Run -f net10.0-android
```

Select the platform target for Windows or, on macOS, iOS and Mac Catalyst. Create or open a note, select text if needed, and choose an AI action from the editor toolbar.

### Project Structure

The solution contains `MauiNotes/` for the application and `CustomRichTextEditor/` for the editor adapter. The app folder contains `Controls/`, `Models/`, `Services/`, `ViewModels/`, `Views/`, `Platforms/`, and `Resources/`.

### Troubleshooting and Documentation

- **AI action unavailable:** Check all three Azure environment variables.
- **Result not applied:** The note or selection may have changed during the request.
- **Sample notes appear:** The saved JSON may be damaged or use an unsupported version.
- **Build fails:** Confirm .NET 10 workloads and Syncfusion package restore.

Documentation: [Syncfusion RichTextEditor](https://help.syncfusion.com/maui/rich-text-editor/getting-started), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Selected or full note content is sent to Azure OpenAI. Avoid confidential text and review the deployment's data-handling policy before use. The prompt constrains output but cannot guarantee that facts, meaning, or formatting are preserved.

Review the result before keeping it, especially for legal, medical, work, or published notes. Revert and undo help recover content, but they do not replace backups or human review.

## Limitations

- Live AI requires valid Azure configuration; there is no AI fallback.
- Requests are limited to 20,000 input characters and 2,000 output tokens.
- A response is not applied if the note or selection changes.
- Notes are stored locally in one JSON file and are not synchronized.
- Invalid persistence falls back to sample data.
- Platform layouts differ; Android uses separate list and editor pages.
