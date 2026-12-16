# AI-Powered Requirement Conflict Detector

## Demo GIF

![AI-Powered Requirement Conflict Detector demo](conflictdetector.gif)

This recording shows an earlier version of the interface. The layout has changed since it was made.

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
- **Conflict review:** search conflicts, then select a row to see both requirements, the explanation, and the suggested resolution.
- **Report export:** save the conflicts as an Excel workbook or a PDF file. Long rows continue across PDF pages.

## AI Workflow

1. **Input:** the user loads sample data or imports a file. Requirements stay in memory for the session.
2. **Request:** **Detect conflicts** sends the requirements to an Azure OpenAI chat model, asking for JSON at a temperature of `0`.
3. **Two-pass analysis:** above 40 requirements, the first pass finds candidate pairs and the second checks only those pairs.
4. **Validation:** the app keeps only pairs whose IDs exist in the imported set. Invalid JSON is reported as a failure.
5. **Output:** valid pairs appear in the conflict grid, with counts in the summary cards.

Azure OpenAI errors show a friendly message: 401 and 404 (key or deployment mismatch), 429 (rate limit), content filter blocks, and timeouts.

## AI Models and Services

- **Azure OpenAI chat completions:** the sample uses a chat model deployment that you configure. The model reads the requirements and returns JSON.
- **Azure OpenAI client library:** the `Azure.AI.OpenAI` package sends the requests.
- **CsvHelper:** reads CSV files during import.

The sample does not call any other AI service. Any chat model deployment that supports JSON responses in your Azure OpenAI resource can be used.

## Syncfusion Controls Used

- **SfDataGrid (Syncfusion.Maui.DataGrid):** shows the requirements table and the detected conflicts. Explanations wrap inside the grid rows.
- **SfPopup (Syncfusion.Maui.Popup):** the export dialog where the user chooses PDF or Excel.
- **SfButton (Syncfusion.Maui.Buttons):** all action buttons.
- **SfBusyIndicator (Syncfusion.Maui.Core):** the progress indicator. The project does not reference `Syncfusion.Maui.Core` directly; it arrives as a dependency of the other Syncfusion packages.
- **Syncfusion.XlsIO.Net.Core and Syncfusion.Pdf.Net.Core:** create the reports. These are libraries, not UI controls.

The search box, cards, and labels use standard .NET MAUI controls.

## Getting Started

### Prerequisites

- The .NET 11 SDK, with the .NET MAUI workload for each platform you build
- An Azure OpenAI resource with a chat model deployment
- A Syncfusion license key for .NET MAUI controls. See the [Syncfusion .NET MAUI documentation](https://help.syncfusion.com/maui/introduction/overview) if the build shows a license message.

### Target frameworks and platforms

The project targets .NET 11 (`net11.0`):

| Target | Minimum OS version | Status |
|--------|--------------------|--------|
| `net11.0-android` | Android 7.0 (API 24) | Compiled in the sandbox |
| `net11.0-ios` | iOS 15.0 | Not built; needs macOS with Xcode |
| `net11.0-maccatalyst` | Mac Catalyst 17.0 | Not built; needs macOS with Xcode |
| `net11.0-windows10.0.19041.0` | Windows 10 (build 17763 or later) | Not built; needs Windows |

The iOS, Mac Catalyst, and Windows targets are added only on machines that can build them. No target has been run on a device or emulator.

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
4. Select **Export report**, then choose PDF or Excel in the export dialog. The app shows the file name when the report is saved.

Reports are saved to:

- **Android:** the app's Downloads folder in external storage.
- **iOS and Mac Catalyst:** the app's data folder in its sandbox.
- **Windows:** your Downloads folder.

## Responsible AI Considerations

- **Privacy:** requirement text is sent to your Azure OpenAI resource. Check your organization's data policies before you use real requirements.
- **Accuracy:** the model can miss conflicts or report false ones. Review every pair before you act on it.
- **Security:** this sample calls Azure OpenAI from the client app, so the key can be extracted. Production apps should call the model through a secured backend.
- **Human oversight:** suggested resolutions are starting points for stakeholder discussion.

## Limitations

- **Session only:** requirements and results are held in memory. Closing the app clears them.
- **Model dependence:** results depend on the chat model and its prompt. The same input can produce different wording, and results are not guaranteed to be complete.
- **Client-side key:** the configuration model is suitable for demonstrations, not for production.
- **Import formats:** only `.xlsx` and `.csv` files are supported. The import reads the first worksheet of an Excel file.
- **Large requirement sets:** above 40 requirements, the first pass still sends every requirement, so several hundred requirements can exceed the model's context window. No maximum set size has been measured. Test your own set size first.
- **Platform testing:** only the Android build has been compiled. No target has been run.
