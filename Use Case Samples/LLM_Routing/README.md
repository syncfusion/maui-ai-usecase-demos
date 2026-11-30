# LLM Routing

![LLM Routing demo](LLMRoutingDemo.gif)

## Overview

LLM Routing is a .NET MAUI chat sample that classifies each question and routes it to a low-, standard-, or high-capability Azure OpenAI model. The response displays the selected model, token usage, and an estimated cost.

The sample demonstrates cost-aware routing in a chat interface. Users can ask text questions or attach an image for analysis by the selected answer model.

## AI Capabilities

### Query Complexity Routing

`gpt-4.1-nano` classifies each current text message as `LOW`, `STANDARD`, or `HIGH`. LOW uses `gpt-4.1-nano`, STANDARD uses `gpt-4.1-mini`, and HIGH uses `gpt-5.6-luna`. Any other classifier response routes to the low model. The classifier does not receive images or earlier chat turns.

### Answer and Image Generation

The selected model receives the current user message with a concise assistant instruction. Supported image types are PNG, JPG, JPEG, GIF, WEBP, and BMP. The app sends only the first supported, non-empty image up to 10 MB; unsupported, empty, and oversized files are skipped. Image detail is set to Auto.

### Token Usage, Cost, and Errors

Each answer shows Azure-reported input and output tokens. Estimated cost is calculated per 1,000 tokens using configured input and output prices; the classifier call is not included. Replies longer than 8,500 characters are truncated and end with `(more)…`. Routing and generation errors appear in the chat.

The built-in per-1K prices are $0.0001/$0.0004 for nano, $0.0004/$0.0016 for mini, and $0.003/$0.012 for `gpt-5.6-luna` input/output. Environment variables can override the prices.

## Key Features

### Chat Composer

`SfAIAssistView` provides text entry, attachment, and voice input. Selected files appear as chips until a text message is sent. Picking a file alone does not submit a request. The chat disables conversation history and scrolls to the latest response.

### Routing Status and Answers

An answer card first shows classifier progress, then the selected model and generation status. Completed cards show the formatted answer, model name, token counts, and estimated cost. `SfMarkdownViewer` displays headings, lists, tables, links, and code.

## AI Workflow

```text
Current User Text
        ↓
gpt-4.1-nano Classifier
        ↓
LOW / STANDARD / HIGH
        ↓
Selected Azure OpenAI Model
        ↓
Text or Text + Supported Image
        ↓
Answer + Tokens + Estimated Cost
```

The classifier sees text only. Each message is routed independently without previous conversation context.

## AI Models and Services

### Models and Pricing

| Tier | Model | Default input/output price per 1K tokens |
| --- | --- | --- |
| Low | `gpt-4.1-nano` | $0.0001 / $0.0004 |
| Standard | `gpt-4.1-mini` | $0.0004 / $0.0016 |
| High | `gpt-5.6-luna` | $0.003 / $0.012 |

`AzureOpenAIService` creates model-specific Azure clients, classifies queries, generates answers, and passes usage data to `CostCalculator`. Prices are estimates; the app does not bill users.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MainPage` | Chat UI and response templates. |
| `MainPageViewModel` | Sends messages and updates routing status. |
| `AzureOpenAIService` | Classifier and answer requests. |
| `ChatItems` | Response item data. |
| `AIAssistTemplateSelector` | Selects the routed answer card. |
| `CostCalculator` | Calculates displayed usage estimates. |

## Syncfusion Controls Used

- `SfAIAssistView` — chat, input, and attachments.
- `SfMarkdownViewer` — formatted model answers.
- MAUI `ActivityIndicator` — routing and generation progress.

## Getting Started

### Prerequisites

- .NET 10 SDK and the MAUI workload for the target platform.
- Azure OpenAI deployments for the three model identifiers.
- Azure AI OpenAI, CommunityToolkit.Mvvm, and Syncfusion packages referenced by the project.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and the Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure Endpoints, Keys, and Prices

Set shared or model-specific environment variables:

- `AZURE_API_BASE` and `AZURE_API_KEY`: shared endpoint and key.
- `AZURE_API_BASE_<MODEL>` and `AZURE_API_KEY_<MODEL>`: per-model endpoint and key.
- `AZURE_PRICE_INPUT_<MODEL>` and `AZURE_PRICE_OUTPUT_<MODEL>`: optional per-1K prices.

The model suffix is uppercased and non-alphanumeric characters become underscores, such as `GPT_4_1_NANO`. Per-model settings override shared settings. Without credentials, placeholder values are used and requests fail. Do not commit keys.

### Restore, Build, and Run

From `Use Case Samples/LLM_Routing`:

```text
dotnet restore LLM_Routing/LLM_Routing.csproj
dotnet build LLM_Routing/LLM_Routing.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows. iOS and Mac Catalyst require macOS.

### Project Structure

`LLM_Routing/` contains `Models/`, `Services/`, `ViewModels/`, `Platforms/`, `Resources/`, `MainPage.xaml`, and `MauiProgram.cs`.

### Troubleshooting and Documentation

- **Azure request fails:** Check shared and per-model endpoint/key variables.
- **Image is ignored:** Confirm its type and size; only the first supported image up to 10 MB is used.
- **Unexpected tier:** The classifier must return one of three labels; unknown text selects low.
- **Unexpected cost:** Set price variables to match Azure billing.

Documentation: [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion MarkdownViewer](https://help.syncfusion.com/maui/markdownviewer/getting-started), and [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/).

## Responsible AI Considerations

User prompts and image attachments are sent to Azure OpenAI. Routing sends the text to both the classifier and the selected answer model. Avoid sensitive information and confirm that the deployment's data policies are appropriate.

The classifier may choose an unsuitable tier, and model answers may be incorrect. Verify important responses. Cost figures use configurable estimates, omit the classifier call, and may not match the provider bill.

## Limitations

- Azure credentials and deployed models are required for live responses.
- Each query is independent; previous messages are not sent.
- The classifier does not inspect images.
- Only one supported image up to 10 MB is sent.
- Classifier usage is excluded from displayed cost.
- Replies over 8,500 characters are truncated.
- Cost estimates depend on configured prices and are not billing data.
