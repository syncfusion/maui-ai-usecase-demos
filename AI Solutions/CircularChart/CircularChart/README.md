<?xml version="1.0" encoding="UTF-8"?>
<readme format="github-markdown"><![CDATA[

# AI-Powered Natural Language Grouping in .NET MAUI Circular Chart

## Demo

![AI-Powered Natural Language Grouping in .NET MAUI Circular Chart](CircularChart.gif)

## Overview

Visualizing data with numerous small segments in a circular chart can make it difficult to identify significant categories and compare their contributions. Grouping smaller segments into a single category helps simplify the visualization and improve readability.

This sample demonstrates how to dynamically group data in a doughnut chart using natural language with the Syncfusion® .NET MAUI Circular Chart and Azure OpenAI.

Users can describe their grouping requirements or select predefined suggestions to combine qualifying data points into an **Others** segment. The application supports grouping based on numerical values, percentages, and angles.

Azure OpenAI interprets the user's request and generates appropriate grouping settings. The application validates these settings before applying them to the chart.

This approach simplifies chart customization and enables users to explore data without manually configuring grouping properties.

## AI Capabilities

The application uses Azure OpenAI to interpret natural language requests and generate context-aware chart grouping settings.

The AI considers:

- User-defined grouping requirements.
- Current chart data and individual data values.
- Percentage contribution of each data point.
- Angular contribution of each chart segment.
- Relative ranking of data points.
- Appropriate grouping modes and thresholds.

Users can enter requests such as:

- Group values below 25.
- Group segments contributing less than 10 percent.
- Group segments with angles below 30 degrees.
- Keep the top five categories.
- Merge the smallest three categories.
- Remove grouping.

Alternatively, users can select predefined suggestion chips without manually entering a grouping request.

The AI generates structured grouping recommendations containing:

- Grouping mode.
- Grouping threshold.
- Explanation of the recommended grouping.

The application supports three grouping modes:

| Grouping Mode | Description |
| --- | --- |
| Value | Groups data points based on their numerical values. |
| Percentage | Groups data points based on their percentage contribution to the total. |
| Angle | Groups data points based on their angular contribution in degrees. |

The application validates the generated settings before updating the chart.

## Key Features

### Natural Language Data Grouping

Customize chart grouping by describing the desired result in everyday language instead of manually configuring chart properties.

### Quick Prompt Suggestions

Get started quickly using four predefined suggestion chips:

- Group values below 25.
- Group values below 50.
- Group values below 100.
- Remove grouping.

These suggestions reduce manual typing and help users explore different grouping configurations.

### Multiple Grouping Modes

Group chart segments using numerical values, percentages, or angles based on the user's visualization requirements.

Each grouping mode provides a different way to simplify the chart and highlight significant data categories.

### Dynamic Chart Updates

Apply validated AI-generated grouping settings to the doughnut chart.

Qualifying data points are combined into an **Others** segment, helping users reduce visual clutter and focus on significant categories.

### Ranking-Based Grouping

Explore grouping requests based on the relative ranking of data points, such as retaining the largest categories or combining the smallest categories.

The AI translates these requests into appropriate grouping thresholds.

### Remove Grouping

Restore the ungrouped chart by entering a natural language request or selecting the **Remove grouping** suggestion.

This allows users to return to the original data visualization and explore alternative grouping configurations.

### AI Response Validation

Validate the AI-generated grouping mode and threshold before applying them to the chart.

If the response is invalid or the request fails, the application retains the existing chart configuration and displays an appropriate status message.

### Processing Feedback

Display a busy indicator and status messages while processing AI requests to keep users informed about the operation.

### MVVM Architecture

Separate the user interface, application state, validation, and AI service logic using the Model-View-ViewModel architecture.

## AI Workflow

The application follows a structured workflow to transform natural language requests into chart grouping configurations.

1. The user enters a grouping request or selects a predefined suggestion chip.

2. The user initiates the operation using the **Update Chart** action.

3. The application prepares a structured prompt containing the user's request and current chart data.

4. The chart data is provided with individual values, percentage contributions, and angular contributions.

5. Azure OpenAI analyzes the request and returns a proposed grouping mode, threshold, and explanation.

6. The application validates the returned grouping settings and checks whether the threshold is within the supported range.

7. Valid grouping settings are applied to the doughnut series using its `GroupMode` and `GroupTo` properties.

8. The chart combines qualifying data points into an **Others** segment and updates the visualization.

9. The user reviews the updated chart and can submit another request to refine or remove grouping.

A null grouping threshold represents a request to remove grouping.

If the AI response is unavailable or invalid, the application retains the existing chart configuration and displays a status message.

## AI Models and Services

The application integrates Azure OpenAI to interpret natural language requests and generate chart grouping settings.

| Service | Purpose |
| --- | --- |
| Azure OpenAI | Interprets user requests and generates structured grouping recommendations based on the current chart data. |
| AI service layer | Prepares AI requests, communicates with Azure OpenAI, and processes responses. |
| Response validation | Validates the generated grouping mode and threshold before applying the settings to the chart. |

The application requires an Azure OpenAI chat model deployment capable of processing natural language requests and returning structured responses.

The AI service and validation logic are separated from the user interface, supporting maintainability and future enhancements.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| Syncfusion® .NET MAUI Circular Chart (`SfCircularChart`) | Displays data using a circular chart and supports dynamic grouping of chart segments. |
| Doughnut Series (`DoughnutSeries`) | Visualizes individual data contributions and combines qualifying data points into an Others segment. |

The doughnut series uses the following grouping properties:

| Property | Purpose |
| --- | --- |
| `GroupMode` | Specifies whether grouping is based on numerical values, percentages, or angles. |
| `GroupTo` | Defines the threshold used to determine which data points are grouped. |

These properties allow the application to dynamically update the chart based on validated AI-generated grouping settings.

For additional information, refer to the [Syncfusion® .NET MAUI documentation](https://help.syncfusion.com/maui/).

## Getting Started

### Prerequisites

Before running the application, ensure that you have:

- A supported version of Visual Studio with the .NET MAUI workload installed.
- .NET 10 SDK.
- An Azure OpenAI resource and compatible chat model deployment.
- Syncfusion® .NET MAUI Toolkit NuGet package (`Syncfusion.Maui.Toolkit`).
- Syncfusion® .NET MAUI Buttons NuGet package (`Syncfusion.Maui.Buttons`).
- Syncfusion® .NET MAUI Core NuGet package (`Syncfusion.Maui.Core`).
- A valid Syncfusion® license for any included components that require licensing.

Refer to the [Syncfusion® .NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements) for additional information.

### Configure the Application

1. Download or clone the sample repository.
2. Open the project in Visual Studio.
3. Restore the required NuGet packages.
4. Navigate to `SmartCircularChart/Services/AzureBaseService.cs`.
5. Configure your Azure OpenAI endpoint, deployment name, and API key using the corresponding configuration fields.
6. Register your Syncfusion® license if required by the included components.
7. Select a supported target platform.
8. Build and run the application.

Use your own Azure OpenAI credentials and keep sensitive configuration values out of source control.

The client-side credential configuration is intended for local development and demonstration purposes. Production applications should use a secure backend service to manage AI credentials.

### Explore the Application

1. Launch the AI-powered Circular Chart application.
2. Review the data displayed in the doughnut chart.
3. Enter a grouping request or choose one of the four suggestion chips.
4. Select **Update Chart** to process the request.
5. Review the updated chart and grouping feedback.
6. Enter another request to explore alternative grouping configurations.
7. Select **Remove grouping** and update the chart to restore the original visualization.

For example, select the **Group values below 50** suggestion and select **Update Chart** to combine qualifying data points into an **Others** segment.

### Project Structure

| File or Folder | Purpose |
| --- | --- |
| `MainPage.xaml` | Defines the application interface, doughnut chart, prompt input, and suggestion controls. |
| `ViewModel/CircularChartViewModel.cs` | Manages application state, grouping requests, and chart updates. |
| `Services/AzureBaseService.cs` | Contains the Azure OpenAI service configuration. |
| `Services/` | Contains AI communication and response validation logic. |

### Troubleshooting

If a grouping request fails, verify the Azure OpenAI configuration, network connectivity, and deployment availability.

If an AI response is rejected, ensure that the generated grouping mode is one of the supported values:

- `Value`
- `Percentage`
- `Angle`

The grouping threshold must satisfy the following conditions:

| Grouping Mode | Supported Threshold |
| --- | --- |
| Value | Nonnegative numerical value. |
| Percentage | Between 0 and 100. |
| Angle | Between 0 and 360 degrees. |

If the chart does not update as expected, verify the AI-generated grouping settings and the doughnut series bindings for `GroupMode` and `GroupTo`.

If the grouping result differs from the user's intended request, provide a more specific description and generate another recommendation.

## Responsible AI Considerations

AI-generated grouping settings should be treated as visualization recommendations rather than definitive analytical decisions.

- Review the updated chart before using it for reporting or decision-making.
- Verify that the selected grouping mode and threshold align with the intended analysis.
- Review boundary values when applying grouping thresholds.
- Ensure that grouping does not conceal important data categories.
- Avoid including confidential business information or sensitive data in AI requests.
- Review applicable Azure OpenAI privacy and data-handling requirements.
- Protect Azure OpenAI credentials and avoid committing sensitive information to source control.
- Use a secure backend service to manage AI credentials in production applications.

The application sends the user's request and current chart data to Azure OpenAI for processing.

Although response validation helps prevent unsupported grouping settings, it does not guarantee that the generated grouping accurately represents the user's intent.

Human review remains important to ensure that the resulting visualization is accurate, meaningful, and appropriate for its intended purpose.

## Limitations

- AI-powered grouping requires Azure OpenAI connectivity.
- Generated grouping recommendations may vary for identical requests.
- Natural language requests may occasionally be interpreted differently from the user's intended grouping requirements.
- Grouping is limited to numerical values, percentages, and angles supported by the doughnut series.
- Grouping thresholds include data points equal to the specified boundary, which may differ from strictly less-than requests.
- Ranking-based requests may not retain or merge the exact number of requested categories when multiple data points have identical boundary values.
- Suggestion chips represent predefined grouping requests rather than dynamically generated suggestions.
- Invalid AI responses do not update the chart.
- AI response validation does not guarantee the analytical suitability of the resulting visualization.
- The application is intended for demonstration and does not replace a comprehensive data analysis or visualization solution.

]]></readme>