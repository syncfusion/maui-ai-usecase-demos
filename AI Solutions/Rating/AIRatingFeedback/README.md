# AI Feedback Rating with .NET MAUI Rating

![AI feedback rating in Syncfusion Rating](AIRatingFeedback.gif)

## Overview

This sample demonstrates using written customer-support feedback to suggest a satisfaction score in Syncfusion `SfRating`. A user describes an experience, and the app asks Azure OpenAI to return a value from 0 to 5. The suggested rating appears as a read-only five-star control.

This is a focused control integration sample, not a customer-feedback management system. It does not save feedback or ratings.

## AI Capabilities

The model is prompted to assess the described support experience using factors such as issue resolution, response time, professionalism, helpfulness, and expressed satisfaction. It returns one decimal number, and the app parses it using invariant culture and clamps it to the range 0.0–5.0.

The model can return a score that does not reflect the user's intent or actual service quality. The score is a suggestion, not a verified measurement or a substitute for a direct survey response.

## Key Features

- Enter up to 300 characters of support feedback.
- Wait for a 500 ms pause in typing before making a request.
- Show an activity indicator while Azure OpenAI evaluates the text.
- Display a read-only rating from 0 to 5.
- Cancel an earlier request when the text changes.
- Ignore stale responses so an older result cannot overwrite a newer one.
- Show configuration and request errors in the app.

Clearing the editor resets the score to zero and cancels pending analysis. No feedback history or export feature is implemented.

## AI Workflow

```text
Feedback text changes
          ↓
Cancel prior request and reset score
          ↓
Wait 500 ms and verify request version
          ↓
Send feedback to Azure OpenAI
          ↓
Parse numeric response and clamp 0–5
          ↓
Update read-only SfRating
```

The app validates the endpoint format and required credential values at startup. When a request fails, the view model presents an error message. Cancellation and a request-version check prevent a late response from updating the visible score.

## AI Models and Services

`OpenAIService` uses `AzureOpenAIClient` and the Azure AI OpenAI chat-completions API. The service reads endpoint, deployment, and key from `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT_NAME`, and `AZURE_OPENAI_API_KEY`. The deployment determines the model; the code requests a single numeric answer rather than a structured explanation.

The app uses `CommunityToolkit.Mvvm`-style observable view-model logic and Syncfusion `SfRating`, `SfCardView`, and `SfTextInputLayout`. No local AI fallback is registered.

## Integrating Azure AI

For the Azure OpenAI prerequisites (resource, chat deployment, endpoint, and API key) and the configuration steps, see [Prerequisites and Platforms](#prerequisites-and-platforms) and [Configure Azure OpenAI](#configure-azure-openai). This section covers only the integration code.

### GetResultsFromAI

`GetResultsFromAI` in `AIRatingFeedback/Services/OpenAIService.cs` is the only method that communicates with Azure OpenAI. It:

1. Throws `InvalidOperationException` when the client was not configured from the environment variables.
2. Sends the system prompt and the customer's feedback as chat messages to the chat deployment, passing the caller's cancellation token. No internal timeout is set.
3. Trims the first completion item and parses it with `NumberStyles.Float` and the invariant culture, so a value such as `1,5` is rejected rather than read as 15.
4. Clamps a parsed rating to 0.0–5.0 and throws `InvalidOperationException` when the text is not a number.
5. Rethrows `OperationCanceledException` so superseded requests can be ignored, and wraps `RequestFailedException` in `InvalidOperationException` with the HTTP status.

```csharp
public async Task<double> GetResultsFromAI(string feedback, CancellationToken cancellationToken = default)
{
    if (_client is null)
    {
        throw new InvalidOperationException(
            "Azure OpenAI is not configured. Set the AZURE_OPENAI_ENDPOINT, " +
            "AZURE_OPENAI_DEPLOYMENT_NAME, and AZURE_OPENAI_API_KEY environment variables.");
    }

    var messages = new List<ChatMessage>
    {
        new SystemChatMessage(SystemPrompt),
        new UserChatMessage(feedback)
    };

    try
    {
        ChatCompletion response = await _client
            .GetChatClient(_deploymentName)
            .CompleteChatAsync(messages, cancellationToken: cancellationToken);

        string result = response.Content[0].Text.Trim();

        // Note: NumberStyles.Float deliberately excludes AllowThousands so that a
        // model response like "1,5" is not parsed as 15 (which would then clamp to 5).
        if (double.TryParse(result, NumberStyles.Float, CultureInfo.InvariantCulture, out double rating))
        {
            return Math.Clamp(rating, 0.0, 5.0);
        }

        throw new InvalidOperationException(
            $"AI returned a value that could not be parsed as a number: '{result}'.");
    }
    catch (OperationCanceledException)
    {
        // Debounce / superseded by a newer keystroke — propagate so the
        // caller can ignore the cancellation.
        throw;
    }
    catch (RequestFailedException ex)
    {
        throw new InvalidOperationException(
            $"Azure OpenAI request failed (HTTP {(int)ex.Status} {ex.Status}). {ex.Message}", ex);
    }
}
```

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfRating` | Displays the suggested score as a read-only five-star rating. |
| `SfCardView` | Holds the feedback and rating experience in a card. |
| `SfTextInputLayout` | Provides the character-limited feedback editor container. |

The multiline editor, activity indicator, and error label are standard MAUI controls.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `Syncfusion.Maui.Inputs`, `Syncfusion.Maui.Cards`, and `Syncfusion.Maui.Core`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

The app reads the three environment variables above when `OpenAIService` is constructed. Ensure the values are available to the running app process, not only to a separate terminal. Mobile packaged apps may not inherit shell variables, so use an appropriate development configuration. Do not package a long-lived key in a distributed client; use a secured backend for production.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Rating/AIRatingFeedback/AIRatingFeedback/AIRatingFeedback.csproj"
dotnet build "AI Solutions/Rating/AIRatingFeedback/AIRatingFeedback/AIRatingFeedback.csproj" -f net10.0-android
```

Select another supported target on its required build host. Launch the app, enter a short description of a support experience, and pause typing to see the suggested rating. Try clearing or replacing the text to verify cancellation and refresh behavior.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AIRatingFeedback/Services/OpenAIService.cs` | Credential validation and Azure rating request. |
| `AIRatingFeedback/ViewModels/MainViewModel.cs` | Debounce, cancellation, stale-response protection, and UI state. |
| `AIRatingFeedback/MainPage.xaml` | Rating card, editor, busy indicator, and error label. |
| `AIRatingFeedback/MainPage.xaml.cs` | Forwards editor text changes to the view model. |
| `AIRatingFeedback/MauiProgram.cs` | Registers services and applies platform editor styling. |

If the startup alert appears, confirm that all three environment variables are valid and available to the app process. If the score does not update, check the visible error message and verify the deployment name. See [Syncfusion Rating](https://help.syncfusion.com/maui/rating/getting-started), [Syncfusion Cards](https://help.syncfusion.com/maui/cards/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), and [Azure AI documentation](https://learn.microsoft.com/azure/foundry/).

## Responsible AI Considerations

Feedback text is sent to Azure OpenAI. Do not enter personal, financial, or confidential information unless its use is approved. The generated score is subjective and may be inconsistent across similar text. Treat it as an optional signal and let a person review the original feedback before acting.

## Limitations

- The editor accepts up to 300 characters and supports one feedback item at a time.
- A 500 ms debounce reduces calls but does not guarantee a response for every edit.
- The score is a model-generated suggestion and is not calibrated or independently validated.
- The control is read-only; users cannot manually select or correct the suggested rating.
- No feedback, rating, or analysis history is stored.
- Azure credentials are required for analysis; there is no offline fallback.
