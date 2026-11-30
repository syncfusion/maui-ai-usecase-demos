# AI-Powered Food Search with .NET MAUI AutoComplete

## Demo GIF

![AI-powered food search in AutoComplete](ai_smart_filter_autocomplete.gif)

## Overview

This sample demonstrates using Syncfusion `SfAutocomplete` with an Azure OpenAI-backed filter. Instead of matching only the characters typed, the filter sends a natural-language food query and the sample's fixed food list to an AI service, then presents the returned names as suggestions.

The sample is a control integration demo, not a menu, nutrition guide, or ordering application. Its data is a bundled collection of food names. Try searches such as “vegetarian snack,” “something spicy,” or “sweet dessert” to explore the intended interaction.

## AI Capabilities

The filter prompt asks the model to interpret a food query, consider terms such as meal type, ingredients, diet, and preparation, and return relevant names from the supplied list. It requests one item per line and no explanation. The application does not include previous requests in the model input, so each search is handled independently.

This is not a verified diet or allergy checker. The model sees item names rather than ingredient labels, and its interpretation may be incomplete or incorrect.

## Key Features

### Natural-Language Filtering

Typing a phrase starts custom filtering through `AutocompleteFilterBehavior`. The behavior supplies the available food names and the user's current text to the prompt, then exposes the completion as AutoComplete suggestions.

### Fixed Sample Data

The view model provides food examples across meal, dessert, drink, seafood, and other categories. The list is local sample data; the app does not search a restaurant menu or a remote catalog.

### Loading and Credential Feedback

The page binds a loading indicator to filter activity. The Azure service checks its configured values and can show an alert when its endpoint or credentials are invalid. Network and completion failures are written to debug output and may prevent suggestions from appearing.

## AI Workflow

```text
User types a food query
          ↓
SfAutocomplete custom filter
          ↓
Prompt + fixed food-name list
          ↓
Azure OpenAI chat completion
          ↓
Split response into suggestion names
          ↓
Display suggestions in AutoComplete
```

The control invokes the filter as the text changes. A cancellation token is replaced when a newer query arrives, so earlier requests can be superseded. The response is split into lines and displayed; the implementation does not confirm that every returned name exactly matches an item in the source list.

## AI Models and Services

`AzureOpenAIService` integrates Azure OpenAI through Microsoft Semantic Kernel's chat-completion service. It builds a kernel for the configured chat deployment and sends a fresh chat history containing the current prompt. The project does not select a model by a fixed model identifier; Azure uses the deployment configured for the service.

The prompt asks for food filtering and includes the available names. It is not a structured JSON contract, and no confidence score or evidence is returned. The commented alternative provider code is not part of the active sample.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfAutocomplete` | Accepts a query and displays the custom filtered suggestions. |
| `SfTextInputLayout` | Provides the search field's hint and input styling. |

The food list, page layout, and loading indicator use standard .NET MAUI controls and collections.

## Getting Started

### Prerequisites and Platforms

- .NET 9 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- Access to restore the project's NuGet packages.
- A valid Syncfusion license where required for your use.

The project targets `net9.0-android`, `net9.0-ios`, and `net9.0-maccatalyst`. It adds `net9.0-windows10.0.19041.0` when building on Windows. The iOS and Mac Catalyst targets require a supported Apple build host and workloads. Tizen is commented out and is not an active target.

### Configure the AI Service

The endpoint, deployment, and key are currently string constants in `AIFilterAutocomplete/AIService/AzureOpenAIService.cs`. They are placeholder values, not environment-variable lookups. Replace them locally with values from the same Azure resource before running; do not commit credentials or package a production API key in a client app. For production, put the credential behind a secured service.

### Restore, Build, and Run

From the repository root, restore and build the project for an available target:

```text
dotnet restore "AI Solutions/AutoComplete/Smart_Filtering/AIFilterAutocomplete/AIFilterAutocomplete.csproj"
dotnet build "AI Solutions/AutoComplete/Smart_Filtering/AIFilterAutocomplete/AIFilterAutocomplete.csproj" -f net9.0-android
```

For another supported target, replace the framework with its target listed above and build on the required host. Launch the app on a selected device or emulator from Visual Studio or VS Code, enter a food query, and choose one of the returned suggestions.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AIFilterAutocomplete/AIService/` | Semantic Kernel and Azure OpenAI connection. |
| `AIFilterAutocomplete/CustomFilter/` | `IAutocompleteFilterBehavior` implementation and prompt. |
| `AIFilterAutocomplete/Model/` | Food suggestion model. |
| `AIFilterAutocomplete/View/` | AutoComplete page and bindings. |
| `AIFilterAutocomplete/ViewModel/` | Sample food list and loading state. |

If a request fails, check the local service values, Azure deployment access, and debug output. If restore or build reports a path-length error, move or rename the repository to a shorter path and rebuild. See [Syncfusion AutoComplete](https://help.syncfusion.com/maui/autocomplete/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Search text and the sample food list are sent to the configured Azure service. Do not enter personal or confidential data. Model-generated suggestions are not verified ingredient, allergen, religious-diet, or health advice. Check product labels and consult reliable sources for dietary decisions.

## Limitations

- Results depend on the chat deployment and prompt; they are not guaranteed to be relevant or complete.
- The model receives names only, not verified ingredients or dietary metadata.
- Returned lines are not validated against the original list, so an invented or misspelled suggestion can appear.
- The integration sends the current query, not conversation history.
- Credential values are source placeholders and are not loaded from a secure configuration provider.
- This sample has no live menu, ranking explanation, offline AI mode, or persistent search history.
