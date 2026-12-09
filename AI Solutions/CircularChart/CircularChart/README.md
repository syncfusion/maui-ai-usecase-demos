<?xml version="1.0" encoding="UTF-8"?>
<readme format="github-markdown"><![CDATA[
# Demo GIF

![Demo of natural-language grouping in a doughnut chart](CircularChart.gif)

The recording shows suggestions and chart updates.

# Overview

This .NET MAUI sample lets users change how a doughnut chart groups data by describing the desired result in ordinary language. For example, a user can ask to combine small product values into an **Others** slice. Grouping can make a chart with many small slices easier to read and compare.

Developers can explore combining a Syncfusion chart with AI. Azure OpenAI interprets the request and suggests settings; the application validates them before changing the chart.

# AI Capabilities

The AI interprets the prompt and current chart data, sorted from largest to smallest, including each slice's value, percentage, and angle. It returns a grouping mode, threshold, and short explanation.

The three modes compare a slice's value, its percentage of the total, or its angle in degrees. The sample also describes requests to keep the top N slices, merge the smallest N slices, and remove grouping. These are interpretations of a request, so check that the resulting chart matches what you intended.

For example, **Group by value under 25** is documented as selecting a value threshold of 25. The sample states that values equal to 25 are included, despite the word "under"; use a clear request and review boundary values carefully.

# Key Features

- **Doughnut chart:** Displays the current data as slices and can combine qualifying slices into **Others**.
- **Grouping controls:** Supports value, percentage, and angle thresholds through the chart's grouping properties.
- **Prompt suggestions:** Choose a preset to fill the prompt field. The demo offers values below 25, 50, or 100, and a remove-grouping option.
- **Progress and feedback:** Shows a busy indicator and a status message while a request is processed.
- **Response validation:** Checks proposed grouping settings before applying them. The chart remains unchanged when a request fails or a response is rejected.
- **Reset:** Accepts a request to remove grouping.

# AI Workflow

1. Review the chart and type a grouping request, or select a suggested prompt to fill the field.
2. Select **Update Chart**. The application sends the prompt and current chart data to Azure OpenAI.
3. The service returns a proposed mode, threshold, and explanation. A null threshold represents a request to remove grouping.
4. The application validates the returned settings. If validation fails, it displays a status message and leaves the chart unchanged.
5. If the settings are accepted, the chart applies them and combines qualifying slices into **Others**. Review the chart and submit another request if the result is not what you expected.

# AI Models and Services

The sample uses **Azure OpenAI** and requires a user-provided chat model deployment. The submitted README identifies no model or version; confirm your deployment supports chat completion requests.

No mock or alternative service is described. Verify offline support in the source. Availability and charges depend on your Azure resource.

# Syncfusion Controls Used

| Control | Purpose | Documentation |
| --- | --- | --- |
| `SfCircularChart` | Displays the chart; its doughnut series uses grouping settings to combine slices. | [Syncfusion .NET MAUI documentation](https://help.syncfusion.com/maui/system-requirements) |

Buttons and Core packages are also listed, but individual controls are not identified.

# Getting Started

## Prerequisites

- Visual Studio 2022 with the latest update, or later, with the .NET MAUI workload installed.
- .NET 10 SDK.
- An Azure OpenAI resource and a chat model deployment.
- The Syncfusion .NET MAUI Toolkit package, plus the Buttons and Core packages listed in the sample's prerequisites.

Check the [Syncfusion .NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements). The submitted README does not identify tested platforms or versions; confirm them in the project.

## Configure and run

1. Obtain the sample project. The submitted README does not provide a repository URL or download instructions.
2. Open the project in Visual Studio and restore its dependencies. Confirm the correct solution or project file in the supplied source.
3. In `SmartCircularChart/Services/AzureBaseService.cs`, configure your own Azure OpenAI endpoint, chat deployment name, and API key using the corresponding fields. Do not share these values or commit them to source control.
4. Select an available, supported target, build the project, and run it. Exact build commands and tested targets were not supplied; verify them against the project.

Client-side configuration is for local experiments. For production, keep credentials on a protected backend. Environment variables alone do not protect secrets embedded in a distributed client.

## Try the sample

Select **Group values below 50** under **Try a suggestion**, then select **Update Chart**. Review the slices combined into **Others**. You can also select the suggestions for 25 or 100, or type your own request. The documented threshold includes values equal to the threshold, so check boundary values. To undo grouping, select **Remove grouping**, then select **Update Chart**.

## Troubleshooting and project information

If a request fails, read the status line. Check your Azure resource configuration and that the deployment supports chat completion requests. If a response is rejected, verify that its mode is `Value`, `Percentage`, or `Angle`; its threshold must be nonnegative, at most 100 for percentage, and at most 360 for angle. Developers can also check the doughnut series bindings for `GroupMode` and `GroupTo`.

The UI is described in `MainPage.xaml`, the view model in `ViewModel/CircularChartViewModel.cs`, and the Azure service and validator in `Services`. Consult the repository license and original legal notice; confirm their applicability before publication.

# Responsible AI Considerations

The prompt and current chart data are sent to Azure OpenAI. Do not enter sensitive prompts or use confidential chart data unless your organization has approved the service and its data-handling arrangements. Review the service's applicable privacy and retention settings.

AI can misunderstand a request or choose an unexpected threshold. Validation checks the response format and ranges, but it does not establish that the grouping is appropriate for the user's intent. A person should review the resulting chart before using it to communicate or make decisions. Protect credentials and treat this sample as a demonstration, not a production security design.

# Limitations

- AI grouping depends on a working Azure OpenAI resource and a compatible chat deployment; requests can fail or return invalid settings.
- A threshold groups slices at or below the selected value. Tied values at a boundary can affect the number of slices retained or merged, including for ranking requests.
- The submitted README does not specify tested platforms, persistence behavior, a mock service, or a particular model. Verify these details in the source before making claims about them.
- The application is a sample; its client-side credential configuration is not suitable for a production distribution.
]]></readme>
