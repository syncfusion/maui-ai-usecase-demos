# AI Fruit Selection with .NET MAUI ComboBox

## Demo GIF

![AI fruit selection in the Syncfusion ComboBox](smartcombobox_fruits.gif)

## Overview

This sample demonstrates applying an AI-generated selection to a Syncfusion multi-select ComboBox. The user enters a natural-language request, such as a preference for hydrating or high-fibre fruit, and the app asks Azure OpenAI to choose matching names from a fixed menu.

The app is a control integration example, not a nutrition service or shopping application. It contains a local set of 50 fruit entries with sample category and nutrition-related tags. There is no live product catalog, purchase flow, or medical assessment.

## AI Capabilities

### Menu Matching

The prompt includes the user's request and the fruit names with their sample tags. Azure OpenAI is asked to return exact menu names, one per line, with no prose, and at most ten selections. The user can describe an intent rather than choosing each fruit manually.

### Applying Results

The view model parses the response, removes common list formatting and duplicates, and applies only names that match entries in the local menu. It clears the previous selection before applying a new AI selection. If no valid names are returned, no fruit is selected.

The tag values are authored sample data, not a verified nutrition database. AI output should not be treated as health or dietary advice.

## Key Features

- Enter a natural-language fruit request.
- Select multiple items from the ComboBox dropdown.
- Display selected values as wrapping tokens.
- Use checkboxes in dropdown rows to change selection.
- Show loading and request-error states.
- Clear the query and current selections.
- Select fruits manually after an AI request.

## AI Workflow

```text
User request
    ↓
ViewModel combines request and fruit menu
    ↓
Azure OpenAI chat completion
    ↓
Parse response names and remove list formatting
    ↓
Match names against the local fruit collection
    ↓
Update ComboBox selections and tokens
```

The request uses a system instruction and one user message. The service does not send previous conversation turns. A 30-second cancellation token bounds the request, and the view model shows a timeout or service error when the request does not complete successfully.

## AI Models and Services

`FruitSelectionAzureAIService` uses the `Azure.AI.OpenAI` 2.1.0 SDK, `AzureOpenAIClient`, and a chat deployment. It returns plain text rather than a structured schema. The prompt asks for exact names, and the view model matches those names against the source collection before updating the selected items.

No fixed model is selected in the project; the Azure deployment name determines the serving model. The local menu and tags are included with each request.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfComboBox` | Shows the fruit menu and manages multiple selections. |
| `SfTextInputLayout` | Contains the natural-language request editor and clear affordance. |

The ComboBox uses a custom item template with a fruit name and checkbox. Token wrapping and the selected-items binding show and maintain the chosen fruits.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for the target platform.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI` and `Syncfusion.Maui.Inputs`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst targets on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

Set the endpoint, deployment name, and API key in `SmartAIComboBox/SmartAIComboBox/AIService/FruitSelectionAzureAIService.cs`. The checked-in values are placeholders; the app does not read environment variables. Keep real credentials out of source control. Since a key included in a client package can be extracted, route production requests through a secured backend.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/ComboBox/Multi Select ComboBox/SmartAIComboBox/SmartAIComboBox.csproj"
dotnet build "AI Solutions/ComboBox/Multi Select ComboBox/SmartAIComboBox/SmartAIComboBox.csproj" -f net10.0-android
```

Choose another target framework from the project on its supported host when needed. Run the app from Visual Studio or VS Code, enter a request, and review the resulting selected tokens. You can then change the selection in the dropdown.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `SmartAIComboBox/SmartAIComboBox/AIService/` | Azure OpenAI service contract and implementation. |
| `SmartAIComboBox/SmartAIComboBox/Model/` | Fruit model and sample metadata. |
| `SmartAIComboBox/SmartAIComboBox/View/` | ComboBox, query input, and selection template. |
| `SmartAIComboBox/SmartAIComboBox/ViewModel/` | Menu, parsing, selection state, and request handling. |
| `SmartAIComboBox/SmartAIComboBox/Converters/` | Small UI state converter. |

For authentication errors, check the resource endpoint, API key, and deployment name together. If no items appear, verify that the completion includes exact menu names. See [Syncfusion ComboBox](https://help.syncfusion.com/maui/combobox/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The current request and the sample fruit list are sent to Azure OpenAI. Do not include personal or confidential information. The sample tags are not validated nutritional facts; do not use the generated selection to diagnose, treat, or manage a health condition or allergy.

## Limitations

- The menu contains only the fruit entries included in the sample.
- The model can misunderstand a vague request or return no usable names.
- Selection depends on exact name matching after basic response cleanup.
- Sample nutrition and health tags are illustrative, not authoritative.
- Credentials are source placeholders and are not loaded from secure configuration.
- The app does not save selections or maintain conversational context.
