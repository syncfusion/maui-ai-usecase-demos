# AI-Powered Requirement Conflict Detector

## Demo GIF

![AI-Powered Requirement Conflict Detector demo](conflictdetector.gif)

This recording shows an earlier version of the interface. The layout has changed since it was made, and a new recording is pending.

## Overview

Teams gather requirements from many stakeholders. Contradictions often surface late, when they cause rework and test failures.

This .NET MAUI sample helps business analysts find those contradictions early. The app loads requirements from an Excel or CSV file, sends them to Azure OpenAI, and lists each conflicting pair with an explanation and a suggested resolution. Analysts can export the findings to an Excel or PDF report.

For example, the app flags this pair:

- **R001:** Guest users can access reports.
- **R015:** Authentication is required for all reports.

Both requirements cannot be enforced at the same time, so the analyst asks the stakeholders to decide which rule applies.

## AI Capabilities

The AI compares requirements across the whole set and identifies contradictions, opposing business rules, and mutually exclusive requirements. It returns each conflict as structured data with:

- The two requirement IDs
- A plain-language explanation
- A suggested stakeholder action

General application features, such as importing files, searching, and exporting reports, do not use AI. The AI only decides which requirements conflict and why.

## Key Features

- **Sample data and file import:** load built-in sample requirements, or import an `.xlsx` or `.csv` file.
- **Requirements view:** review all loaded requirements in a data grid.
- **Conflict detection:** run one AI analysis across the set.
- **Conflict review:** search conflicts by ID, requirement text, or explanation. Select a row to open a details popup with both requirements, the explanation, and the suggested resolution.
- **Report export:** save the conflict list as an Excel workbook or a PDF file in the Downloads folder.

## AI Workflow

1. **Input:** the user loads sample data or imports a file. The app keeps the requirements in memory for the current session.
2. **Request:** when the user selects **Detect conflicts**, the app sends the requirements to an Azure OpenAI chat model. The request asks for a JSON response and uses a temperature of `0` for repeatable results.
3. **Two-pass analysis:** for sets with more than 40 requirements, the first pass finds candidate pairs. The second pass checks only the requirements in those pairs. This keeps each request small.
4. **Validation:** the app parses the JSON and keeps only pairs whose IDs exist in the imported set. An invalid response is reported as a failure.
5. **Output:** the valid pairs appear in the conflict grid, with counts in the summary cards.

The prompt asks the model to report each pair once, use only existing IDs, and ignore duplicates and risks.

## AI Models and Services

- **Azure OpenAI chat completions:** the sample uses a chat model deployment that you configure. The model reads the requirements and returns JSON.
- **Azure OpenAI client library:** the `Azure.AI.OpenAI` package sends the requests.
- **CsvHelper:** reads CSV files during import.

The sample does not call any other AI service. Any chat model deployment that supports JSON responses in your Azure OpenAI resource can be used.

## Syncfusion Controls Used

- **SfDataGrid (Syncfusion.Maui.DataGrid):** shows the requirements table and the detected conflicts. Explanations wrap inside the grid rows.
- **SfPopup (Syncfusion.Maui.Popup):** the export dialog where the user chooses PDF or Excel.
- **SfButton (Syncfusion.Maui.Buttons):** all action buttons.
- **SfBusyIndicator (Syncfusion.Maui.Core):** the progress indicator while detection or export runs.
- **Syncfusion.XlsIO.Net.Core:** creates the Excel report. This is a library, not a UI control.
- **Syncfusion.Pdf.Net.Core:** creates the PDF report. This is a library, not a UI control.

The search box, cards, and labels use standard .NET MAUI controls, because Syncfusion does not provide a replacement for them in this sample.

## Getting Started

### Prerequisites

- A development environment with the .NET 10 SDK and the .NET MAUI workload for your target platform
- An Azure OpenAI resource with a chat model deployment
- A Syncfusion license key for .NET MAUI controls. See the [Syncfusion .NET MAUI documentation](https://help.syncfusion.com/maui/introduction/overview) if the build shows a license message.

The project targets Android, iOS, and Mac Catalyst. The Windows target is included when you build on Windows.

### Configure Azure OpenAI

Set these environment variables before you start the app. The app reads them when you run an analysis.

| Variable | Value |
|----------|-------|
| `AZURE_OPENAI_ENDPOINT` | The base URL of your Azure OpenAI resource. |
| `AZURE_OPENAI_API_KEY` | An API key from the same resource. |
| `AZURE_OPENAI_DEPLOYMENT_NAME` | The name of your chat model deployment. |

If a variable is missing, the app shows a message when you run an analysis. Never commit real values to source control.

### Build and Run

1. Clone or download this repository.
2. Open `AI Solutions/DataGrid/ConflictDetector/ConflictDetector.slnx`.
3. Restore NuGet packages.
4. Build and run the `ConflictDetector` project on your target platform.

### Use the App

1. Select **Try sample data**, or select **Import requirements** to load an `.xlsx` or `.csv` file. An import file needs a `Requirement ID` column and a `Requirement Text` column. Other columns are ignored. Rows with an empty ID or text, and duplicate IDs, are skipped.
2. Select **Detect conflicts**. A progress overlay shows while the analysis runs.
3. Select a row in the conflict grid to open its details. Select **Close** to return.
4. Select **Export report**, then choose PDF or Excel in the export dialog. The file is saved to the Downloads folder.

## Responsible AI Considerations

- **Privacy:** requirement text is sent to your Azure OpenAI resource. Check your organization's data policies before you use real requirements.
- **Accuracy:** the model can miss conflicts or report false ones. Review every pair before you act on it.
- **Security:** this sample calls Azure OpenAI from the client app, so an API key stored in the app can be extracted. For production, call the model through a secured backend and keep the key on the server.
- **Human oversight:** the suggested resolutions are starting points for stakeholder discussion, not decisions. People make the final call.

## Limitations

- **Session only:** requirements and results are held in memory. Closing the app clears them.
- **Model dependence:** results depend on the chat model and its prompt. The same input can produce different wording, and results are not guaranteed to be complete.
- **Client-side key:** the configuration model is suitable for demonstrations, not for production.
- **Import formats:** only `.xlsx` and `.csv` files are supported. The import reads the first worksheet of an Excel file.
- **Platform support:** the Windows target is available only when you build on Windows.
- **Scale:** large production requirement sets are not validated.
