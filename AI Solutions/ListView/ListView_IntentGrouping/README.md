# AI-Assisted Feedback Analysis with .NET MAUI ListView

## Demo GIF

![Feedback grouping in Syncfusion ListView](ListView_Windows.gif)

## Overview

This sample demonstrates analyzing a bundled feedback dataset and browsing it in Syncfusion `SfListView`. Azure OpenAI can assign an intent, confidence, and priority to each feedback item; users can then enter a grouping request such as `theme`, `priority`, or `month` and view the items in corresponding sections.

This is a control and AI integration sample, not a customer-support platform. It uses local sample records and does not connect to a ticket system or store customer feedback.

## AI Capabilities

When Azure credentials are configured in the source, the model analyzes feedback text and returns structured categories, summaries, intent assignments, and confidence values. The configured AI taxonomy is specific to the sample's feedback domain. If the source constants remain placeholders, the app registers a deterministic local analyzer instead.

The grouping request is resolved locally into one of the supported modes. The list then groups by existing fields such as rating, priority, sender, customer type, product, business impact, trend, or month. The model helps classify records, but it does not create arbitrary new grouping fields.

## Key Features

- Browse bundled feedback records in a flat list or grouped list.
- Group by rating, priority, intent/theme, sender, customer type, product or service, business impact, trend, or month.
- Show intent, summary, count, and confidence information for analyzed data.
- Expand and collapse grouped sections.
- Cancel an active Azure analysis.
- Display the active analyzer name and a status message.
- Use a local rule-based analyzer when credentials are not configured.

An unrecognized grouping prompt resolves to a flat list. Azure request errors are surfaced in the status area rather than silently presented as a successful AI grouping.

## AI Workflow

```text
Bundled feedback dataset
          ↓
Azure OpenAI or local rule-based analysis
          ↓
Intent, confidence, priority, and summaries
          ↓
Local grouping-prompt resolution
          ↓
Group by selected existing field
          ↓
Display sections in SfListView
```

The analyzer runs when the sample loads and again when the user selects **Group**. A local resolver maps natural-language terms to supported grouping modes; a grouping behavior applies the corresponding `GroupDescriptor` to the list.

## AI Models and Services

`AzureOpenAIIntentAnalyzer` uses Azure OpenAI chat completions and requests a JSON-object response. `IntentAnalyzerService` provides a deterministic local alternative when `AzureBaseService.IsConfigured` is false. `GroupingPromptResolver` maps supported prompt words locally, while the view model projects the analyzed items into locally defined buckets.

Azure credentials are source constants in `Services/AzureBaseService.cs`, not environment variables. The service's startup and status diagnostics can display the endpoint host and a partial API-key fingerprint. Do not share screenshots of those diagnostics; a fingerprint is still credential-related information.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfListView` | Displays feedback items and groups them with expandable headers. |

The prompt input, action buttons, status banner, group headers, and summaries use standard MAUI controls and sample templates.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment only if testing the remote analyzer.
- NuGet access to `Azure.AI.OpenAI` and `Syncfusion.Maui.ListView`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure the Analyzer

To try Azure analysis, update the endpoint, deployment, and key placeholders in `ListView_IntentGrouping/Services/AzureBaseService.cs`. If they remain placeholders, the app uses the local rule-based analyzer and still supports the sample grouping modes. Do not commit credentials or distribute a client containing a long-lived API key; use a secured backend for production.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/ListView/ListView_IntentGrouping/ListView_IntentGrouping/ListView_IntentGrouping.csproj"
dotnet build "AI Solutions/ListView/ListView_IntentGrouping/ListView_IntentGrouping/ListView_IntentGrouping.csproj" -f net10.0-android
```

Choose another target when its workload and build host are available. Launch the app, wait for the initial analysis, enter a supported term such as `ratings`, `priority`, `theme`, or `month`, and select **Group**. Use **Reset** to return to a flat list.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `ListView_IntentGrouping/Models/` | Feedback records, categories, and grouping models. |
| `ListView_IntentGrouping/Services/` | Azure and local analyzers, prompt resolver, taxonomy, and scoring. |
| `ListView_IntentGrouping/ViewModels/` | Analysis state, grouping, and list projection. |
| `ListView_IntentGrouping/Behaviors/` | Adds or removes the ListView group descriptor. |
| `ListView_IntentGrouping/MainPage.xaml` | Search prompt, status, and ListView presentation. |

If the Azure analyzer is not selected, confirm the source values are complete and valid. If a remote call fails, the status area reports the problem; the app does not automatically replace a failed configured Azure request with local results. Avoid sharing the credential banner. See [Syncfusion ListView](https://help.syncfusion.com/maui/listview/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Feedback text is sent to Azure OpenAI when the Azure analyzer is enabled. Use only bundled or authorized data, and avoid sending personal or confidential comments without approval. Intent, priority, and confidence are model-generated estimates. Review the original feedback before making customer-care or business decisions.

## Limitations

- The sample uses bundled feedback data and does not import, save, or synchronize tickets.
- Grouping modes are limited to the local resolver's supported terms and existing fields.
- The local analyzer is deterministic but rule-based, not an LLM.
- A configured Azure request failure displays an error instead of automatically falling back.
- The credential diagnostics expose the endpoint host and partial key fingerprint.
- Model classifications and summaries may be incomplete or incorrect.
