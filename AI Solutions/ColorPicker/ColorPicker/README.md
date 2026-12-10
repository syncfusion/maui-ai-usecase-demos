
<?xml version="1.0" encoding="UTF-8"?>
<readme format="github-markdown"><![CDATA[
# AI-Powered Color Palette Generation in .NET MAUI ColorPicker

## Demo

![AI-Powered Color Palette Generator](colorPalette.gif)

## Overview

Choosing a color palette that aligns with an application's purpose, industry, and visual identity can be challenging. Designers and developers often spend considerable time exploring different color combinations before finding a suitable theme.

This sample demonstrates how to generate color palettes using natural language with the Syncfusion® .NET MAUI ColorPicker and Azure OpenAI.

Users can describe their application or select a predefined industry suggestion to explore relevant color palettes. The application generates three distinct palette recommendations, each containing five colors, a theme name, and a match percentage.

The generated palettes are displayed using the Syncfusion® .NET MAUI ColorPicker, allowing users to preview, compare, and select colors that suit their application.

This approach simplifies color exploration and helps developers and designers make more informed design decisions.

## AI Capabilities

The application uses Azure OpenAI to interpret natural language descriptions and generate context-aware color palette recommendations.

The AI considers:

- Application purpose and industry.
- Desired mood and visual style.
- Color harmony and combinations.
- Visual accessibility considerations.
- Relevance to the user's description.

Users can enter descriptions such as:

- A calm healthcare dashboard.
- A professional banking application.
- A vibrant travel booking application.
- A modern e-commerce platform.

Alternatively, users can explore predefined suggestion chips without having to compose a description from scratch.

For each successful generation request, the AI provides three distinct palette recommendations containing:

- Theme name.
- Match percentage.
- Five hexadecimal color values.
- Rationale behind the recommendation.

The recommendations are arranged from the highest to the lowest match percentage, helping users compare the suggested themes.

## Key Features

### Natural Language Palette Generation

Generate color palettes by describing an application's purpose, industry, or desired visual style in everyday language.

### Quick Prompt Suggestions

Get started quickly using four predefined industry-based suggestion chips:

- Healthcare
- Finance
- Travel
- E-commerce

These suggestions reduce manual typing and help users explore different application themes.

### Multiple Palette Recommendations

Receive three distinct palette recommendations for each successful generation request, providing alternative color combinations to explore.

### Theme Names and Match Percentages

View descriptive theme names and AI-generated match percentages to compare how closely each recommendation aligns with the input description.

### Interactive Color Selection

Preview five colors in each recommendation using the Syncfusion® .NET MAUI ColorPicker in inline palette mode.

Users can interact with individual colors and select their preferred palette.

### Generation Feedback

Display a busy indicator and status messages during palette generation to keep users informed about the request's progress.

### Default and Fallback Palettes

Display built-in palettes when the AI response is unavailable or invalid, allowing users to continue exploring colors.

### MVVM Architecture

Separate the user interface, application state, and AI service logic using the Model-View-ViewModel architecture.

## AI Workflow

The application follows a structured workflow to transform user descriptions into interactive color palettes.

1. The user enters an application description or chooses a predefined suggestion chip.

2. The user initiates palette generation using the **Generate Palettes** action.

3. The application prepares a structured prompt containing the selected description and palette generation requirements.

4. Azure OpenAI analyzes the description and returns three palette recommendations in JSON format.

5. The application parses the response and validates the generated palette data and color values.

6. Valid recommendations are arranged according to their match percentages.

7. Each palette is assigned to a Syncfusion® .NET MAUI ColorPicker using its `PaletteColors` property.

8. The generated palettes are displayed for users to preview, compare, and select.

If the AI response is unavailable or invalid, the application displays predefined fallback palettes instead.

## AI Models and Services

The application integrates Azure OpenAI to generate color palette recommendations from natural language descriptions.

| Service | Purpose |
| --- | --- |
| Azure OpenAI | Interprets user descriptions and generates structured color palette recommendations. |
| Palette generation service | Prepares AI requests, processes responses, and provides fallback palettes. |

The application requires an Azure OpenAI chat model deployment capable of generating structured JSON responses.

The AI service is separated from the user interface, supporting maintainability and future enhancements.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| Syncfusion® .NET MAUI ColorPicker (`SfColorPicker`) | Displays generated color palettes and enables interactive color selection. |

The ColorPicker is configured in inline palette mode to display five colors within each recommendation.

Its `PaletteColors` property allows the application to dynamically update the displayed colors based on the AI response.

For additional information, refer to the [Syncfusion® .NET MAUI documentation](https://help.syncfusion.com/maui/).

## Getting Started

### Prerequisites

Before running the application, ensure that you have:

- A supported version of Visual Studio with the .NET MAUI workload installed.
- .NET 10 SDK.
- An Azure OpenAI resource and compatible chat model deployment.
- Syncfusion® .NET MAUI Inputs NuGet package.
- A valid Syncfusion® license key.

Refer to the [Syncfusion® .NET MAUI system requirements](https://help.syncfusion.com/maui/system-requirements) for additional information.

### Configure the Application

1. Download or clone the sample repository.
2. Open the project in Visual Studio.
3. Restore the required NuGet packages.
4. Configure your Azure OpenAI endpoint, deployment name, and API key in the application's Azure OpenAI service.
5. Register your Syncfusion® license.
6. Select a supported target platform.
7. Build and run the application.

Use your own Azure OpenAI credentials and keep sensitive configuration values out of source control.

### Explore the Application

1. Launch the AI Color Palette Generator.
2. Enter an application description or choose one of the four suggestion chips.
3. Select **Generate Palettes** to generate recommendations.
4. Compare the generated theme names, colors, and match percentages.
5. Explore individual colors using the ColorPicker.
6. Select your preferred palette or generate another set using a different description.

For example, choose the Healthcare suggestion to explore healthcare-oriented color themes.

### Troubleshooting

If palette generation fails, verify the Azure OpenAI configuration, network connectivity, and deployment availability.

If fallback palettes appear, check whether the AI service returned a valid response.

If generated colors are not displayed correctly, verify the hexadecimal color values and the ColorPicker's palette configuration.

## Responsible AI Considerations

AI-generated palettes should be treated as design recommendations rather than definitive design decisions.

- Review generated colors before using them in an application.
- Validate color contrast against applicable accessibility standards.
- Treat match percentages as AI-generated relevance estimates, not verified accuracy measurements.
- Avoid including confidential business or personal information in prompts.
- Protect Azure OpenAI credentials and avoid committing sensitive information to source control.
- Use a secure backend service to manage AI credentials in production applications.

Human review remains important to ensure that selected colors align with branding, usability, and accessibility requirements.

## Limitations

- AI-powered palette generation requires Azure OpenAI connectivity.
- Generated recommendations may vary for identical descriptions.
- Match percentages are subjective AI-generated estimates.
- Generated palettes do not guarantee compliance with accessibility standards.
- Each successful AI response is designed to provide three palettes with five colors each.
- The suggestion chips represent predefined industry categories rather than dynamically generated suggestions.
- Fallback palettes may not reflect the user's specific description.
- The application is intended for demonstration and does not replace a comprehensive design system or accessibility evaluation.

]]></readme>