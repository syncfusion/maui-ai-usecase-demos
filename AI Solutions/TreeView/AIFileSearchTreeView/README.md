# AI File Search with .NET MAUI TreeView

## Demo GIF

![AI file search in Syncfusion TreeView](ai-file-search-treeview.gif)

## Overview

This sample demonstrates natural-language search over a bundled virtual file tree displayed in Syncfusion `SfTreeView`. Users can search for files by purpose or topic; matching file paths are highlighted and the tree is filtered to matching files and their ancestor folders.

Despite the file-search theme, the sample does not read a device's real filesystem or open files. The repository supplies a fixed set of sample file and folder metadata.

## AI Capabilities

Azure OpenAI compares the search query with each supplied file's path, name, type, keywords, creation date, and modification date. The prompt asks for relevant leaf-file paths in relevance order. The app validates each returned path against the supplied metadata before displaying it.

The service sends metadata, not file contents. A search may return no results because the model missed a match, returned an invalid path, or the service failed. The service returns an empty result list on request errors, and the page may show the same “No matches found” state for those errors.

## Key Features

- Search the sample tree as the user types.
- Debounce requests for 350 ms and cancel older searches.
- Ignore stale results when a newer query is active.
- Show only matched files and their ancestor folders during a search.
- Expand and highlight matching paths.
- Display a match count and restore the full tree when the query is cleared.
- Use a startup alert when Azure credentials are unavailable.

The sample supports search and visual highlighting only; it does not open a file, inspect its contents, or modify the tree's underlying sample records.

## AI Workflow

```text
Search text changes
          ↓
Wait 350 ms and cancel prior request
          ↓
Send query and bundled file metadata to Azure OpenAI
          ↓
Parse returned paths and validate against known files
          ↓
Build a filtered tree of matches and parent folders
          ↓
Display matches in SfTreeView
```

The request includes the full file metadata list for each non-empty search. The view model constructs a filtered tree and marks matching nodes; clearing the entry restores the complete sample tree.

## AI Models and Services

`SemanticSearchService` uses `AzureOpenAIClient` and the Azure chat-completions API. It reads `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT_NAME`, and `AZURE_OPENAI_API_KEY` from the process environment. The configured deployment determines the model.

The service catches request and parsing failures, logs the detail to debug output, and returns an empty list. There is no local semantic-search fallback. The app displays a startup configuration alert when it cannot create an Azure client.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfTreeView` | Displays the hierarchical sample file and folder data. |
| `SfTextInputLayout` | Hosts the search entry. |

The busy indicator, match count, and clear-search action use standard MAUI controls.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `Syncfusion.Maui.TreeView`, and `Syncfusion.Maui.Core`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

Set `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT_NAME`, and `AZURE_OPENAI_API_KEY` in the environment available to the running app. Mobile applications may not inherit shell variables; use a suitable development configuration. Do not place a long-lived production key in a distributed client; use a secured backend.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/TreeView/AIFileSearchTreeView/AIFileSearchTreeView/AIFileSearchTreeView.csproj"
dotnet build "AI Solutions/TreeView/AIFileSearchTreeView/AIFileSearchTreeView/AIFileSearchTreeView.csproj" -f net10.0-android
```

Select another target on its required build host. Launch the app, enter a query such as `recent wireless invoice`, and inspect the filtered tree. Clear the query to restore all bundled folders and files.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AIFileSearchTreeView/Data/` | Creates the bundled virtual file tree. |
| `AIFileSearchTreeView/Model/` | File nodes, metadata, and search result models. |
| `AIFileSearchTreeView/Services/` | Azure semantic search and path validation. |
| `AIFileSearchTreeView/ViewModel/` | Match state, tree filtering, and highlighting. |
| `AIFileSearchTreeView/MainPage.xaml` | Search input, result state, and TreeView. |
| `AIFileSearchTreeView/MainPage.xaml.cs` | Debounce, cancellation, and result application. |

If the startup alert appears, check the three environment values and ensure they are available inside the app process. If a search shows no matches, inspect debug output to distinguish a genuine empty result from a request failure. See [Syncfusion TreeView](https://help.syncfusion.com/maui/treeview/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Every non-empty search sends the user's query and the sample's file metadata, including paths and dates, to Azure OpenAI. Do not adapt the demo to real file metadata without authorization and appropriate data protection. Search results are suggestions; confirm the selected path and file manually.

## Limitations

- The app searches a fixed virtual tree, not the device's actual files.
- File contents are not read or indexed; search uses metadata only.
- Azure OpenAI is required for semantic results; there is no offline search fallback.
- A service error can appear as an empty result or “No matches found.”
- The service validates returned paths against the known list but does not verify the relevance ranking.
- The sample does not open, edit, or manage files.
