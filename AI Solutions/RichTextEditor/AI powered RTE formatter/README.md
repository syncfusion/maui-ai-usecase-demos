# AI Content Formatting with .NET MAUI Rich Text Editor

## Demo GIF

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
