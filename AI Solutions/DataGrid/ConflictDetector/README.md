# AI-Powered Requirement Conflict Detector in .NET MAUI DataGrid

This sample shows how to use Azure OpenAI to find contradictory requirements in a requirement set. The app imports requirements from Excel or CSV, shows them in a Syncfusion .NET MAUI DataGrid, and runs one AI analysis across the set. The grid then shows only the conflicting pairs, with an explanation and a suggested resolution for each pair. Users can export the findings as an Excel or PDF report.

## Overview

Teams collect requirements from many stakeholders and documents. Requirements are often reviewed one at a time, so contradictions surface late. Late conflicts cause rework, scope changes, delays, and test failures.

For example, these two requirements cannot both be enforced:

- R001: Guest users can access reports.
- R015: Authentication is required for all reports.

The AI model compares requirements across the whole set and returns each conflict as structured JSON. The app parses that response and displays it in the DataGrid. A response that is not valid JSON is treated as an analysis failure.

For large sets, the analyzer works in two passes. It first asks the model to find candidate pairs. It then sends only the requirements in those candidate pairs for validation. This keeps the prompt small and removes pairs that do not truly conflict.

## Key Features

- Syncfusion .NET MAUI DataGrid for reviewing requirements and conflict pairs
- Azure OpenAI chat completions with JSON-only responses
- Import of requirements from `.xlsx` and `.csv` files
- Built-in sample data for a quick demonstration
- Conflict-pair grid with search across IDs, requirement text, and explanations
- Detail panel with both requirements, the explanation, and a suggested resolution
- Two-pass analysis for large requirement sets
- Excel and PDF export of the conflict report, saved to the Downloads folder
- MVVM-based commands and state handling
- Cross-platform .NET MAUI application

## How It Works

1. The user loads the sample requirements or imports a file. The app keeps the requirements in memory for the current session.
2. **Detect Conflicts** becomes available when the set has at least two requirements.
3. `ConflictDetectorViewModel` shows a busy overlay and calls `IConflictAnalyzer`.
4. `AzureOpenAIConflictAnalyzer` sends the requirements to the chat completions endpoint. It asks for a JSON object with a `conflicts` array and uses a temperature of `0` for repeatable results.
5. `ConflictResultNormalizer` parses the JSON and keeps only pairs whose IDs exist in the imported set.
6. The view model publishes the pairs to the conflict grid and shows the summary counts.
7. **Export Report** writes the conflict pairs to an Excel workbook or a PDF file in the Downloads folder. The app then asks whether to open the file.

The analyzer switches to the two-pass flow when the set has more than 40 requirements. The first pass returns candidate pairs. The second pass validates only the requirements that appear in those pairs.

## Input File Format

Import files must include these two column headers. The header names are case-insensitive.

| Column               | Description                              |
|----------------------|------------------------------------------|
| `Requirement ID`     | A unique identifier, such as `R001`.     |
| `Requirement Text`   | The requirement statement.               |

Other columns are ignored. Rows with an empty ID or text, and rows that repeat an earlier ID, are skipped. The import status reports how many rows were skipped.

## Prompt Design

The system prompt asks the model to:

- Look only for contradictions, opposing business rules, and mutually exclusive requirements. It ignores duplicates, anomalies, risks, dependencies, and impacts.
- Use only requirement IDs from the input set, and never invent an ID.
- Report each pair once, and omit requirements that do not conflict.
- Return a JSON object with a `conflicts` array. Each item includes the two requirement IDs, a status, an explanation in business language, and a suggested stakeholder action.

The prompt guides the model but cannot guarantee complete or correct results. Review every reported conflict before you act on it.

## Prerequisites

Before you run the sample, make sure that you have:

- Visual Studio 2022 with the .NET MAUI workload, or the .NET 10 SDK with the MAUI workload for your platform
- .NET 10 SDK or later
- An Azure OpenAI resource with a chat model deployment
- A valid Syncfusion license key for Syncfusion .NET MAUI controls

For supported platforms and development environment details, see the [.NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements).

## Configure Azure OpenAI

The app reads its settings from environment variables first. If a variable is not set, it uses the value in `AzureOpenAISettings.Direct`.

| Environment variable      | Value                                                                 |
|---------------------------|-----------------------------------------------------------------------|
| `AZURE_OPENAI_ENDPOINT`   | The base URL of your Azure OpenAI resource, such as `https://<resource>.openai.azure.com/`. |
| `AZURE_OPENAI_API_KEY`    | An API key from the same Azure OpenAI resource as the endpoint.       |
| `AZURE_OPENAI_DEPLOYMENT` | The name of a chat model deployment in that resource.                 |

To configure the values in code, edit `Services/AzureOpenAISettings.cs`:

```csharp
public static AzureOpenAISettings Direct { get; } =
    new("https://<resource>.openai.azure.com/", "<your-api-key>", "<your-deployment-name>");
```

The app treats the placeholder values as not configured and shows a message when you run an analysis. Do not commit a real API key to a public repository. Because this sample calls Azure OpenAI from the client app, any key stored in the app can be extracted. For production apps, call the model through a secured backend and keep the key on the server.

## Run the Sample

1. Clone or download this repository.
2. Open `AI Solutions/DataGrid/ConflictDetector/ConflictDetector.slnx` in Visual Studio 2022, or open the solution in your IDE.
3. Set the three Azure OpenAI values, as described in [Configure Azure OpenAI](#configure-azure-openai).
4. Restore NuGet packages and build the `ConflictDetector` project for your target platform.
5. Run the app, select **Load sample**, and then select **Detect Conflicts**.
6. Select a row in the conflict grid to see its details. Select **Export Report** to save a PDF or Excel report.

The project targets .NET 10 for Android, iOS, and Mac Catalyst. The Windows target is included when you build on Windows.

## Project Structure

| Path                                 | Purpose                                                          |
|--------------------------------------|------------------------------------------------------------------|
| `ConflictDetector/MainPage.xaml`     | The main screen, with the DataGrids, summary cards, and details. |
| `ViewModels/`                        | `ConflictDetectorViewModel`, which holds state and commands.     |
| `Services/AzureOpenAIConflictAnalyzer.cs` | Calls Azure OpenAI and handles the two-pass flow.           |
| `Services/AzureOpenAISettings.cs`    | Reads the endpoint, key, and deployment settings.                |
| `Services/ConflictPromptBuilder.cs`  | Builds the system prompt and user message.                       |
| `Services/ConflictResultNormalizer.cs` | Parses the JSON response and validates the requirement IDs.    |
| `Services/RequirementImporter.cs`    | Imports `.xlsx` and `.csv` requirement files.                    |
| `Services/ConflictReportExporter.cs` | Writes the Excel and PDF reports.                                |
| `Services/InMemoryRequirementRepository.cs` | Holds the requirements and results for the current session. |
| `Services/SampleRequirements.cs`     | Provides the built-in sample requirement set.                    |

## Troubleshooting

### The app reports that Azure OpenAI is not configured

Check that the three settings are set and that none of them is still a placeholder. Environment variables take precedence over `AzureOpenAISettings.Direct`. The app reads the variables when it starts, so restart the app after you change them.

### Azure OpenAI returns 401

The API key must belong to the same Azure OpenAI resource as the endpoint. Copy the key again from the resource in the Azure portal.

### Azure OpenAI returns 404

The deployment name does not match a deployment in the resource. Use the deployment name shown in Azure AI Foundry or the Azure portal, not the model name.

### Import fails with a missing column error

Rename the columns to `Requirement ID` and `Requirement Text`, then import the file again.

### Path too long exception

If the build reports a "Path Too Long" exception, close the IDE, move or rename the repository folder to a shorter path, and rebuild.

## License

Syncfusion has no liability for any damage or consequence that may arise from using or viewing the samples. The samples are for demonstrative purposes. If you choose to use or access the samples, you agree to not hold Syncfusion liable, in any form, for any damage related to use, for accessing, or viewing the samples. By accessing, viewing, or seeing the samples, you acknowledge and agree Syncfusion's samples will not allow you seek injunctive relief in any form for any claim related to the sample. If you do not agree to this, do not view, access, utilize, or otherwise do anything with Syncfusion's samples.
