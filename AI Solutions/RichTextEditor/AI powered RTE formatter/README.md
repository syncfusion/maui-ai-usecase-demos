# AI Content Formatting with .NET MAUI Rich Text Editor

![AI formatting in Syncfusion Rich Text Editor](AI-Powered-RTE-formatter.gif)

## Overview

This sample demonstrates organizing unstructured notes into a titled document with sections and lists in Syncfusion `SfRichTextEditor`. The user enters or pastes text, selects **Format text**, and reviews the returned content in the editor, where it can be edited further.

The sample focuses on a single control integration. It does not save, export, or share documents, and it does not connect to a document-management system.

## AI Capabilities

The Azure OpenAI prompt asks for a structured JSON document containing a title, section headings, paragraphs, bullet items, numbered items, and action items. It instructs the model to preserve the wording and not add information. The service converts the parsed document structure into HTML and HTML-encodes text values before inserting them into markup.

The prompt cannot guarantee exact preservation. A model may omit, repeat, rephrase, or misclassify text. Users should compare the formatted result with the original before relying on it.

## Key Features

- Enter or paste unformatted text into the editor.
- Enable the formatting action when non-whitespace input is available.
- Show a busy state while a request is running.
- Render AI output as HTML in the Rich Text Editor.
- Review and edit the output with the editor toolbar.
- Show configuration, request, or parsing errors in the page.
- Keep the formatting response as structured document data before creating HTML.

The input and formatted output use the same editor: the format command receives the current editor text, and the response is assigned to `HtmlText`.

## AI Workflow

```text
Unformatted editor text
          ↓
Format command passes text to the view model
          ↓
Azure chat-completions request returns JSON
          ↓
Deserialize title, sections, and list items
          ↓
HTML-encode text and build supported markup
          ↓
Display result in SfRichTextEditor
```

The service appends `/chat/completions` to the configured base endpoint and sends the API key in the `api-key` header. The model is asked for the exact document schema; invalid or empty responses are surfaced as errors.

## AI Models and Services

`AzureOpenAIFormattingService` uses `HttpClient` to call an Azure OpenAI chat-completions endpoint. The request names the deployment in the `model` field and asks for JSON output. `FormattedDocument` represents the returned title and sections; helper methods encode text and render headings, paragraphs, and lists.

The project references `Syncfusion.Maui.RichTextEditor`. Endpoint, deployment, and key are source constants, not environment-variable configuration. The current endpoint and key constants are placeholders; the configuration guard does not identify every placeholder value, so a request may fail with an invalid endpoint rather than a clear setup message.

## Integrating Azure AI

For the Azure OpenAI prerequisites (resource, chat deployment, and API key) and the configuration steps, see [Prerequisites and Platforms](#prerequisites-and-platforms) and [Configure Azure OpenAI](#configure-azure-openai). This section covers only the integration code.

### GetResultsFromAI

`GetResultsFromAI` in `SmartRTEFormatter/Services/AzureOpenAIFormattingService.cs` is the only method that calls Azure OpenAI. It:

1. Checks the endpoint and API key constants and throws `InvalidOperationException` before any request when they are unset or still placeholders.
2. Posts the system prompt and the user content to `{BaseEndpoint}/chat/completions` with the `api-key` header, and relies on the default `HttpClient` timeout because no explicit timeout is set.
3. Throws `HttpRequestException` with the status code and response body for a non-success status, and throws `InvalidOperationException` when the first choice has no content.
4. Removes code fences from the reply and deserializes it into `FormattedDocument` with case-insensitive property names, throwing `JsonException` when the result is null.
5. Converts the document to HTML and returns it as `FormattingResult`. Exceptions are not caught here; `MainPageViewModel` shows their messages.

```csharp
public async Task<FormattingResult> GetResultsFromAI(string content)
{
    if (BaseEndpoint.Contains("YOUR_RESOURCE", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(ApiKey) ||
        ApiKey == "YOUR_API_KEY")
    {
        throw new InvalidOperationException(
            "Configure the Azure OpenAI endpoint and API key before formatting content.");
    }

    var requestUri = $"{BaseEndpoint.TrimEnd('/')}/chat/completions";

    using var request = new HttpRequestMessage(
        HttpMethod.Post,
        requestUri);

    request.Headers.Add("api-key", ApiKey);

    request.Content = new StringContent(
        JsonSerializer.Serialize(new
        {
            model = DeploymentName,
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = SystemPrompt
                },
                new
                {
                    role = "user",
                    content =
                    $"""
                    Convert the following content into a structured documentation document.

                    Requirements:

                    - Create logical sections.
                    - Copy every source sentence, phrase, and item exactly as written: same wording, grammar, punctuation, capitalization, spelling, word order, and tense.
                    - Do not rewrite, paraphrase, summarize, correct grammar, fix spelling, or improve the user's text in any way.
                    - Do not merge or split source sentences in a way that changes their wording.
                    - Only restructure the content into title, sections, paragraphs, bulletItems, numberedItems, and actionItems; reorganization is the only allowed change.
                    - Use paragraphs for prose, explanations, descriptions, commands, code, configuration, quoted text, and table data.
                    - Use bulletItems for unordered content, features, requirements, highlights, metrics, and keywords.
                    - Use numberedItems only for ordered procedures or sequences.
                    - Use actionItems only for explicit tasks or responsibilities.
                    - Keep related content together, do not duplicate source items, and do not invent missing information.
                    - Use empty arrays when a category does not apply.
                    - Return valid JSON only with exactly the requested schema.

                    Content:

                    {content}
                    """
                }
            },
            max_completion_tokens = 2500,
            reasoning_effort = "minimal"
        }),
        Encoding.UTF8,
        "application/json");

    using var response = await httpClient.SendAsync(request);

    var responseBody = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        throw new HttpRequestException(
            $"HTTP {(int)response.StatusCode}: {responseBody}");
    }

    using var responseDocument =
        JsonDocument.Parse(responseBody);

    var structuredContent =
        responseDocument.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

    if (string.IsNullOrWhiteSpace(structuredContent))
    {
        throw new InvalidOperationException(
            "Azure OpenAI returned no formatted content.");
    }

    var cleanedJson = RemoveCodeFence(structuredContent);

    var formattedDocument =
        JsonSerializer.Deserialize<FormattedDocument>(
            cleanedJson,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

    if (formattedDocument is null)
    {
        throw new JsonException(
            "Azure OpenAI returned an invalid structured document.");
    }

    return new FormattingResult
    {
        HtmlContent = CreateHtml(formattedDocument)
    };
}
```

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfRichTextEditor` | Accepts source text and displays editable formatted HTML with a toolbar. |

The format action, busy indicator, and error message use standard MAUI controls.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and a compatible chat-completions deployment.
- NuGet access to `Syncfusion.Maui.RichTextEditor`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

For local experimentation, set `BaseEndpoint`, `DeploymentName`, and `ApiKey` in `SmartRTEFormatter/Services/AzureOpenAIFormattingService.cs` to your own resource values. The configured base endpoint must be the URL expected by the code, which appends `/chat/completions`. The project does not read credentials from environment variables or a settings file.

Do not commit credentials or ship a client containing a long-lived API key. Use a secured backend for production. The sample's current placeholder values are not a verified working configuration.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/RichTextEditor/AI powered RTE formatter/SmartRTEFormatter/SmartRTEFormatter.csproj"
dotnet build "AI Solutions/RichTextEditor/AI powered RTE formatter/SmartRTEFormatter/SmartRTEFormatter.csproj" -f net10.0-android
```

Choose another target on its required build host. Launch the app, enter a few notes, select **Format text**, and review the result. Test that generated content is appropriate before using or sharing it.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `SmartRTEFormatter/Models/` | Structured document and formatting result models. |
| `SmartRTEFormatter/Services/` | Azure request, JSON parsing, and HTML generation. |
| `SmartRTEFormatter/ViewModel/` | Formatting command and page state. |
| `SmartRTEFormatter/MainPage.xaml` | Rich text editor, action, busy state, and error display. |
| `SmartRTEFormatter/MainPage.xaml.cs` | Page initialization and editor interactions. |

For a failed request, check that the base endpoint plus `/chat/completions` matches the API route, and verify the key, deployment, and API version expected by the resource. Check the visible error for HTTP or JSON details. See [Syncfusion Rich Text Editor](https://help.syncfusion.com/maui/rich-text-editor/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), and [Azure AI documentation](https://learn.microsoft.com/azure/foundry/).

## Responsible AI Considerations

The source text is sent to Azure OpenAI. Avoid personal, confidential, or regulated content unless the service is approved for it. HTML encoding helps prevent returned text from being interpreted as markup, but it does not verify the accuracy or completeness of the document. Review the output against the source before use.

## Limitations

- The model may not preserve wording exactly despite the prompt.
- Only the returned title, sections, paragraphs, and supported list types are rendered.
- The sample has no save, export, collaboration, or document history feature.
- Endpoint and credential values are source placeholders and are not securely managed.
- The configuration guard does not catch all placeholder strings before sending a request.
- Network or model availability is required; no offline formatter is provided.
