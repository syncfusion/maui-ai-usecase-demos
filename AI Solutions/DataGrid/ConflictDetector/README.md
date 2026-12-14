# AI-Powered Requirement Conflict Detector in .NET MAUI DataGrid

## Demo GIF

Demo GIF: pending. A recording of the import, detection, and export flow will be added before final review.

## Overview

Requirements often come from many stakeholders and documents. Contradictions are usually found late, when they cause rework, scope changes, and test failures.

The Requirement Conflict Detector finds these contradictions early. Users import a requirement set from Excel or CSV, review it in a Syncfusion DataGrid, and run one AI analysis across the whole set. The grid then shows only the conflicting pairs, with an explanation and a suggested resolution for each pair.

For example, these two requirements cannot both be enforced:

- R001: Guest users can access reports.
- R015: Authentication is required for all reports.

The benefits are:

- Conflicts are found before development starts.
- Reviewers see only the pairs that need a decision.
- Findings can be exported as an Excel or PDF report.

## AI Capabilities

The AI model does one job: it detects contradictions between requirements. It reads the requirement set, looks for requirements that cannot be true together, and returns each conflict with an explanation and a suggested stakeholder action.

General application features, such as importing files, searching the grid, and exporting reports, do not use AI. Only the **Detect Conflicts** step calls the model.

The app does not change the requirements. The AI output is a list of suggestions for human review.

## Key Features

- Import requirements from `.xlsx` and `.csv` files, or load a built-in sample set.
- Review the imported requirements in a DataGrid.
- Run one conflict analysis across the set.
- Show only the conflicting pairs, with status and explanation.
- Search the conflict grid by ID, requirement text, or explanation.
- Open a conflict to see both requirements and the suggested resolution.
- Analyze large sets in two passes to keep each request small.
- Export the conflict report to Excel or PDF, then open the file from the app.

## AI Workflow

1. The user loads a sample set or imports a file. The requirements stay in memory for the current session.
2. **Detect Conflicts** becomes available when the set has at least two requirements.
3. The app sends the requirements to the AI model with instructions to return JSON only.
4. The app parses the JSON. It keeps only pairs whose IDs exist in the imported set. A response that is not valid JSON is shown as an error.
5. The conflict grid shows the valid pairs and the summary counts.

For sets with more than 40 requirements, the analysis runs in two passes. The first pass lists candidate pairs. The second pass sends only the requirements in those pairs for validation. This removes pairs that do not truly conflict.

## AI Models and Services

- **Azure OpenAI chat completions** analyze the requirement set. The app requests JSON output and uses a temperature of 0 for more repeatable results.
- **Azure.AI.OpenAI** and **OpenAI** client libraries send the requests.
- **CsvHelper** reads CSV files.
- **Syncfusion.XlsIO** reads Excel files and writes Excel reports.
- **Syncfusion.Pdf** writes PDF reports.

## Syncfusion Controls Used

- **SfDataGrid** (`Syncfusion.Maui.DataGrid`) shows the imported requirements. It also shows the conflict pairs, with single-row selection and a row highlight for conflicts.
- **Syncfusion Core** (`ConfigureSyncfusionCore`) initializes the Syncfusion controls at startup.

The summary cards, search bar, buttons, and details panel use standard .NET MAUI controls.

## Getting Started

### Prerequisites

- Visual Studio 2022 with the .NET MAUI workload, or the .NET 10 SDK with the MAUI workload.
- An Azure OpenAI resource with a chat model deployment.
- A valid Syncfusion license key for the Syncfusion controls.
- A supported platform. The project targets Android, iOS, and Mac Catalyst. The Windows target is built only on Windows.

See the [.NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements) for platform details.

### Configuration

Set these environment variables. Use the values from your own Azure OpenAI resource.

| Variable | Purpose |
|---|---|
| `AZURE_OPENAI_ENDPOINT` | The base URL of your resource. |
| `AZURE_OPENAI_API_KEY` | A key from the same resource. |
| `AZURE_OPENAI_DEPLOYMENT` | The name of a chat model deployment. |

If a variable is not set, the app reads the value in `Services/AzureOpenAISettings.cs`. Placeholder values are treated as not configured. Do not commit a real key to a public repository.

### Build and Run

1. Open `AI Solutions/DataGrid/ConflictDetector/ConflictDetector.slnx`.
2. Set the three environment variables, then restart the IDE so it picks them up.
3. Restore NuGet packages and build the `ConflictDetector` project for your target.
4. Run the app and select **Load sample**.
5. Select **Detect Conflicts**, then select a row in the conflict grid to read its details.
6. Select **Export Report**, choose PDF or Excel, and accept the prompt to open the file.

To use your own requirements, import a file with the columns `Requirement ID` and `Requirement Text`. Other columns are ignored. Rows with an empty ID or text, and rows that repeat an earlier ID, are skipped. The import message reports how many rows were skipped.

## Responsible AI Considerations

- **Privacy:** Requirement text is sent to the Azure OpenAI resource you configure. Use only requirements that your organization allows in that service.
- **Accuracy:** The model can miss conflicts or report false ones. Review every pair before you act on it.
- **Security:** This sample calls Azure OpenAI from the client app, so a key stored in the app can be extracted. For production use, call the model from a secured backend.
- **Human oversight:** The app suggests resolutions. Stakeholders decide what to change. The app never edits the requirements.

## Limitations

- Data is held in memory only. Closing the app discards the requirements and results.
- Detection quality depends on the model and on how clearly the requirements are written.
- Results can vary between runs, even with a temperature of 0.
- Only the first worksheet of an Excel file is imported.
- The app analyzes contradictions only. It does not check duplicates, dependencies, or risks.
- The API key is stored in configuration on the client, as described above.
- The sample targets .NET 10. The Windows target requires a Windows build machine.
- A Syncfusion license is required for the controls.
