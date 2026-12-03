# AI-Powered Natural Language Grouping in .NET MAUI Circular Chart

This sample demonstrates AI-powered data grouping with the Syncfusion® .NET MAUI Circular Chart (`SfCircularChart`). The application integrates Azure OpenAI to understand a natural language request and regroup the slices of a doughnut chart without any manual configuration.

## Overview

The doughnut series can merge small slices into a single "Others" slice through its `GroupMode` and `GroupTo` properties. Choosing the right mode and threshold normally means reading the data and working out the numbers by hand.

This sample uses Azure OpenAI to interpret the user's request and pick those two values automatically.

The AI-powered grouping engine analyzes:

- The user's prompt
- The current chart data, sorted from largest to smallest
- The value, percentage, and angle of every slice
- Ranking requests such as "top N" or "smallest N"
- Requests to remove the grouping

Based on the AI response, the application receives:

- `groupMode` - `Value`, `Percentage`, or `Angle`
- `groupTo` - the threshold, or `null` to remove grouping
- `explanation` - a short reason for the choice

For example, if the user enters:

```text
Group by value under 25
```

The AI returns a response such as:

```json
{
  "groupMode": "Value",
  "groupTo": 25,
  "explanation": "Merge every product whose value is 25 or less."
}
```

Every slice whose value is less than or equal to 25 is merged into a single "Others" slice, and the doughnut chart updates immediately.

## Key Features

- Syncfusion® .NET MAUI Circular Chart (`SfCircularChart`) integration
- Azure OpenAI-powered grouping from natural language
- Support for `Value`, `Percentage`, and `Angle` group modes
- "Top N" and "smallest N" requests converted to a `GroupTo` threshold
- Prompt to remove or reset the grouping
- Response validation before the chart is changed
- Busy indicator and status message during processing
- Chart stays unchanged when the request fails
- MVVM-based architecture
- Cross-platform .NET MAUI application

## Sample

```xaml
<chart:DoughnutSeries
    ItemsSource="{Binding ChartData}"
    XBindingPath="Category"
    YBindingPath="Value"
    PaletteBrushes="{Binding CustomBrushes}"
    Radius="0.82"
    InnerRadius="0.3"
    EnableTooltip="True"
    GroupMode="{Binding GroupMode}"
    GroupTo="{Binding GroupTo}" />
```

### Azure OpenAI Grouping Request

```csharp
private const string SystemPrompt = """
    You configure how a doughnut chart merges small slices into one "Others" slice.
    The chart merges every slice whose measure is less than or equal to GroupTo.
    Return JSON only.
    The response must match this shape:
    {
      "groupMode": "Value|Percentage|Angle",
      "groupTo": number or null,
      "explanation": "string"
    }
    groupMode "Value" compares the slice value, "Percentage" compares its share of the total (0-100),
    and "Angle" compares its angle in degrees (0-360).
    For "keep the top N" set groupTo to the (N+1)th largest value.
    For "merge the smallest N" set groupTo to the Nth smallest value.
    If the user wants no grouping or a reset, set groupTo to null.
    """;

var grouping = await extractionService.ExtractAsync(prompt, ChartData, cancellationToken);
```

### Applying the Grouping to the Chart

```csharp
if (!validator.Validate(grouping, out var errorMessage))
{
    StatusMessage = errorMessage;
    return;
}

// The series merges the small slices into "Others" based on these two values.
GroupMode = grouping.GroupMode;
GroupTo = grouping.GroupTo ?? double.NaN;
```

## How It Works

1. The user enters a request, such as *Group by value under 25*.
2. The user clicks **Update Chart**.
3. `MainPage` passes the prompt to `CircularChartViewModel`.
4. `AzureOpenAIGroupingExtractionService` sends the prompt and the current chart data to Azure OpenAI.
5. Azure OpenAI returns a `GroupingResponse` containing `groupMode`, `groupTo`, and `explanation`.
6. `GroupingResponseValidator` checks the response. If it is invalid, the chart stays unchanged and the reason is shown in the status line.
7. The view model sets `GroupMode` and `GroupTo`.
8. The doughnut series is bound to both properties and merges the small slices into "Others".

## Project Structure

| File | Description |
|------|-------------|
| `MainPage.xaml` / `MainPage.xaml.cs` | UI with the prompt input, **Update Chart** button, status line, and doughnut chart |
| `ViewModel/CircularChartViewModel.cs` | Holds the chart data, prompt, busy state, status text, `GroupMode`, and `GroupTo` |
| `Services/IGroupingExtractionService.cs` | Contract for turning a prompt and chart data into a `GroupingResponse` |
| `Services/AzureOpenAIGroupingExtractionService.cs` | Builds the AI prompt, calls Azure OpenAI, and parses the response |
| `Services/GroupingResponseValidator.cs` | Validates `GroupMode` and `GroupTo` before they reach the chart |
| `Services/AzureBaseService.cs` | Azure OpenAI endpoint, deployment, key, and request URI |
| `Models/GroupingResponse.cs` | Response model returned by the AI service |
| `Models/CircularChartData.cs` | Chart data model with `Category` and `Value` |
| `MauiProgram.cs` | Service, view model, and Syncfusion® registration |

## Prerequisites

Before running the sample, ensure that you have:

- Visual Studio 2022 (latest update) or later with the .NET MAUI workload installed
- .NET 10 SDK
- Azure OpenAI resource and deployment
- Syncfusion® .NET MAUI Toolkit package (includes the Circular Chart)
- Syncfusion® .NET MAUI Buttons and Core packages

For .NET MAUI requirements, refer to: https://help.syncfusion.com/maui/system-requirements

## Azure OpenAI Configuration

Set your Azure OpenAI values in `SmartCircularChart/Services/AzureBaseService.cs` before running the application:

```csharp
protected static readonly string Endpoint = "AZURE_OPENAI_ENDPOINT";
protected static readonly string DeploymentName = "AZURE_OPENAI_DEPLOYMENT";
protected static readonly string ApiKey = "AZURE_OPENAI_KEY";
```

- `Endpoint`: the endpoint from the Azure portal, for example `https://<resource-name>.openai.azure.com/`.
- `DeploymentName`: the name of your chat model deployment.
- `ApiKey`: a key from the same Azure OpenAI resource.

> **Note:** Do not commit real API keys to source control. Client-side keys are for local experiments only. Production apps should broker requests through a backend service.

## Troubleshooting

### Invalid API Key or Endpoint

If the application cannot connect to Azure OpenAI:

- Verify the Endpoint URL.
- Verify the API Key.
- Confirm the Deployment Name exists.
- Ensure the deployment supports chat completion requests.

### Chart Not Updating

If the chart does not change after you select **Update Chart**:

- Read the status line under the prompt. It shows the reason when a request fails or the response is rejected.
- Confirm the AI response contains `groupMode` and `groupTo`.
- Confirm `groupMode` is `Value`, `Percentage`, or `Angle`.
- Confirm `groupTo` is zero or more, no more than 100 for `Percentage`, and no more than 360 for `Angle`.
- Verify that `GroupMode` and `GroupTo` on the `DoughnutSeries` are bound to the view model.

### Grouping Removed Unexpectedly

If the "Others" slice disappears:

- The AI returns `groupTo` as `null` when the request asks for no grouping or a reset.
- Rephrase the prompt with a clear threshold, such as *Group by value under 25*.

### Path Too Long Exception

If you encounter a **"Path Too Long"** exception while building the project:

1. Close Visual Studio.
2. Rename the repository folder to a shorter name.
3. Delete the `bin`, `obj`, and `.vs` folders.
4. Rebuild the project.

## License

Syncfusion has no liability for any damage or consequence that may arise from using or viewing the samples. The samples are for demonstrative purposes. If you choose to use or access the samples, you agree to not hold Syncfusion liable, in any form, for any damage related to use, for accessing, or viewing the samples.

By accessing, viewing, or using the samples, you acknowledge and agree that Syncfusion's samples will not allow you to seek injunctive relief in any form for any claim related to the sample.

If you do not agree to this, do not view, access, utilize, or otherwise interact with Syncfusion's samples.
