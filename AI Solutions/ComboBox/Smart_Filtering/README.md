# AI-Powered Food Filtering with .NET MAUI ComboBox

## Demo GIF

![AI-powered food filtering in ComboBox](ai_smart_filter.gif)

## Overview

This sample demonstrates connecting Syncfusion `SfComboBox` to an AI-backed custom filter. The user types a phrase about food, and the filter asks a chat model to select matching names from the sample's fixed food list.

The intent is to show natural-language filtering inside a control, rather than a production menu or ordering system. The data is local, and the filter is not connected to a restaurant, inventory, or nutrition service.

## AI Capabilities

The prompt asks the model to interpret terms related to food type, ingredients, meal, preparation, and diet, then return relevant names from the supplied list. It requests one item per line and no explanation. Each request uses the current text and list; there is no conversational memory.

The prompt attempts to make dietary distinctions from item names. Because the sample does not include ingredient or allergen records, these suggestions cannot confirm that a food is safe for a particular diet.

## Key Features

- Natural-language filtering through the ComboBox filter behavior.
- A local sample list with food examples from multiple categories.
- A custom `IComboBoxFilterBehavior` implementation.
- Results presented in the ComboBox suggestions.
- A loading state tied to filtering activity.
- A list-based output contract that the app maps back to its source items.

The filter does not provide ranked explanations, confidence values, or product details. The sample demonstrates suggestion filtering only.

## AI Workflow

```text
User types a food query
          ↓
SfComboBox custom filter
          ↓
Current query + local food-name list
          ↓
Azure OpenAI via Semantic Kernel
          ↓
Parse returned names
          ↓
Match results back to ComboBox items
```

When the query is empty or credentials are invalid, the filter clears its results. For a non-empty query, it requests a completion, splits the response into lines, and matches each returned line against source item names using a prefix check.

## AI Models and Services

`ComboBoxAzureAIService` uses Microsoft Semantic Kernel's Azure OpenAI chat-completion connector. The project references Semantic Kernel 1.0.1 and Syncfusion MAUI Inputs. The specific model is determined by the Azure deployment configured in the service, rather than a model identifier in the UI.

The filter sends a prompt that includes the user query, available food names, and a response example. It expects plain text, not JSON. Returned lines are not verified as exact catalog matches before the app uses prefix matching.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfComboBox` | Provides the editable food search and suggestion list. |
| `SfTextInputLayout` | Supplies the hint and visual container for the ComboBox. |

The food items and loading indicator use standard .NET MAUI models and controls.

## Getting Started

### Prerequisites and Platforms

- .NET 9 SDK and the .NET MAUI workload for the target platform.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Microsoft.SemanticKernel` and `Syncfusion.Maui.Inputs`.
- An authorized Syncfusion license where required for your use.

The project targets `net9.0-android`, `net9.0-ios`, and `net9.0-maccatalyst`. It adds `net9.0-windows10.0.19041.0` on Windows. Apple platform builds require a supported macOS toolchain. The commented Tizen target is not enabled.

### Configure Azure OpenAI

The endpoint, deployment, and key are placeholder strings in `AIFilterComboBox/AIService/ComboBoxAzureAIService.cs`. This code does not read environment variables. Replace the values locally for a test deployment; never commit credentials. A production app should call a secured backend rather than package an API key in the client.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/ComboBox/Smart_Filtering/AIFilterComboBox/AIFilterComboBox.csproj"
dotnet build "AI Solutions/ComboBox/Smart_Filtering/AIFilterComboBox/AIFilterComboBox.csproj" -f net9.0-android
```

To try another platform, select its target framework and build on the required host. Launch the app from Visual Studio or VS Code, enter a food phrase, and inspect the filtered suggestions.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AIFilterComboBox/AIService/` | Semantic Kernel chat service setup. |
| `AIFilterComboBox/CustomFilter/` | Custom ComboBox filtering and prompt construction. |
| `AIFilterComboBox/Model/` | Food item data model. |
| `AIFilterComboBox/View/` | ComboBox page and UI bindings. |
| `AIFilterComboBox/ViewModel/` | Fixed food collection and loading state. |

For authentication or deployment errors, check all configured values against the same Azure resource and inspect the debug output. If results are empty, check the service configuration and the completion format. See [Syncfusion ComboBox](https://help.syncfusion.com/maui/combobox/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Food queries and the available item names are sent to Azure OpenAI. Avoid entering sensitive information. AI filtering can misclassify food from its name alone; verify ingredients and dietary suitability with reliable product information before making decisions.

## Limitations

- The fixed food list and prompt do not contain verified ingredients or allergen data.
- The model may invent or abbreviate a result; prefix matching can then return unexpected items or none.
- The request is not validated with a structured response schema.
- Credentials are source placeholders and are not read from environment variables.
- The app has no offline model, catalog updates, result explanations, or prior-query context.
