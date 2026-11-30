# AI-Assisted Duplicate Review with .NET MAUI DataGrid

## Demo GIF

![Duplicate review in Syncfusion DataGrid](duplicate-detection-datagrid.gif)

## Overview

This sample demonstrates reviewing possible duplicate customer records in Syncfusion `SfDataGrid`. It includes a seeded customer list, an **Identify Duplicates** action, editable grid cells, row status and confidence columns, and a delete action for a row flagged as a duplicate.

The sample is a control integration demo, not a production data-quality system. A local heuristic first narrows the candidate pairs; Azure OpenAI evaluates those pairs and returns classifications for the grid to display.

## AI Capabilities

The Azure prompt asks the model to compare candidate records across names, email, phone, address, and company. It requests JSON with a classification, confidence, supporting and conflicting signals, and a short summary. The model is instructed to prefer uncertain or non-duplicate results when evidence is weak.

The service receives only pairs selected by local pre-filter rules, not every possible pair. After the AI response, the view model also adds a local “possible duplicate” result when two normalized addresses match. The displayed confidence is a review aid, not a calibrated probability.

## Key Features

- Scan candidate customer pairs using **Identify Duplicates**.
- Edit a customer row and run a check after the grid cell edit completes.
- Display match confidence and status columns after scan results arrive.
- Highlight rows classified as likely or possible duplicates.
- Delete a row after a confirmation prompt.
- Recalculate remaining row status from the current scan results after deletion.

The edit check runs after a cell edit is committed; it does not analyze every keystroke. The sample seeds its data locally and does not provide a file import or database connection.

## AI Workflow

```text
Seeded customer records
          ↓
Local pair-candidate heuristics
          ↓
Send candidate record details to Azure OpenAI
          ↓
Parse classifications and confidence
          ↓
Merge identical-address local matches
          ↓
Highlight and review in SfDataGrid
```

The pre-filter compares email local parts, phone suffixes, name similarity, company similarity, and address-token overlap. The AI analyzes only the resulting pairs. The UI applies the returned classification and uses a separate local identical-address rule before rendering the result.

## AI Models and Services

`AzureOpenAIDuplicateAnalyzer` uses Azure OpenAI with `Azure.AI.OpenAI` 2.1.0 and asks for JSON-object output. `PairCandidateGenerator` and `StringSimilarity` narrow the record pairs before the network call. The `ViewModel` manages scans, committed edits, deletion, and row updates.

The configured deployment determines the model. The model is instructed to return support and conflict explanations, but the sample does not provide a trained or audited deduplication model.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfDataGrid` | Displays and edits customer records, statuses, and match values. |

The scan action, loading indicator, row templates, and status badges use standard MAUI controls and sample converters.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Azure.AI.OpenAI` and `Syncfusion.Maui.DataGrid`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

The endpoint, deployment name, and key are placeholder constants in `DataGrid_Duplicate_Sample/Services/AzureOpenAIDuplicateAnalyzer.cs`. Replace them locally for a test deployment; they are not read from environment variables. Do not commit credentials. Customer details are sent to Azure OpenAI, so use only approved data and a secured backend for production.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/DataGrid/Duplicate Detection/DataGrid_Duplicate_Sample/DataGrid_Duplicate_Sample.csproj"
dotnet build "AI Solutions/DataGrid/Duplicate Detection/DataGrid_Duplicate_Sample/DataGrid_Duplicate_Sample.csproj" -f net10.0-android
```

Select a supported target on its required build host. Launch the app from Visual Studio or VS Code, run the duplicate scan, then edit a cell to try the committed-edit check. Review the status before deleting a row.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `DataGrid_Duplicate_Sample/Analysis/` | Candidate-pair generation and local similarity helpers. |
| `DataGrid_Duplicate_Sample/Models/` | Customer and AI result models. |
| `DataGrid_Duplicate_Sample/Services/` | Azure analyzer, seed data, and serialization helpers. |
| `DataGrid_Duplicate_Sample/ViewModel/` | Scan, edit, result, and delete behavior. |
| `DataGrid_Duplicate_Sample/MainPage.xaml` | Grid columns, row templates, and scan action. |

For authentication errors, check that the endpoint, key, and deployment belong together. For JSON errors, inspect the model response and debug output. See [Syncfusion DataGrid](https://help.syncfusion.com/maui/datagrid/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The candidate payload includes identifying customer fields such as names, email addresses, phone numbers, and addresses. Use the bundled demonstration records only unless you have approval to transmit other data. Do not treat a model match as proof that records belong to the same person. A human should review evidence before changing or deleting records.

## Limitations

- Local heuristics can omit true duplicates or include unrelated pairs before AI review.
- The AI's confidence is not a verified probability or a substitute for review.
- Identical normalized addresses are locally treated as possible matches even without other evidence.
- The sample's customer records and results are held in memory; no persistence is implemented.
- Client-side credentials are source placeholders and are not securely configured.
- The sample does not include embeddings, live data synchronization, or an audit history.
