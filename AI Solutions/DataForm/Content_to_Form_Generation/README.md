# AI Form Generation from Text with .NET MAUI DataForm

## Demo GIF

![AI form generation in Syncfusion DataForm](AI-Powered-Smart-Form-Generation-DataForm.gif)

## Overview

This sample demonstrates converting free-form text into editable fields in Syncfusion `SfDataForm`. A user can paste a short note containing field names and values, request a form, and review or edit the resulting values.

The sample is a control integration demo, not a document-import product. Azure OpenAI extracts fields from text supplied by the user; the application does not read files, save submissions, or connect to a business database.

## AI Capabilities

The system prompt asks Azure OpenAI to return a JSON object with field names, values, and one of four types: text, number, email, or phone. It asks the model not to invent missing values and to leave a field blank when the input mentions the field but gives no value.

For example, text containing a name and age can produce editable name and numeric fields. The model's output is parsed into a response object. It is not a guarantee of correct extraction: field names, types, and values should be reviewed before use.

## Key Features

- Enter or paste free-form text in a multiline editor.
- Generate a runtime form from the parsed field list.
- Create text, numeric, masked-phone, and email-style fields.
- Edit generated values in DataForm.
- Show a busy indicator while the request is in progress.
- Configure Azure OpenAI using environment-variable values.

The app constructs DataForm items from each parsed field and uses a dictionary-backed item manager for the generated values. It does not persist the form or provide a submit workflow.

## AI Workflow

```text
Free-form text
      ↓
FormViewModel.GenerateFormAsync
      ↓
Azure OpenAI JSON completion
      ↓
Deserialize field name, value, and type
      ↓
Map fields to DataForm items
      ↓
Review and edit in SfDataForm
```

The request includes a system instruction and the user's current text. The service requests a JSON-object response, removes optional code fences, and deserializes the result. The page then creates the DataForm item types from the returned field type.

## AI Models and Services

`AzureFormAIService` uses `AzureOpenAIClient` and `OpenAI.Chat` from `Azure.AI.OpenAI`. It selects the chat deployment from `AzureOpenAIOptions` and calls `CompleteChatAsync` with JSON response formatting. The project includes `CommunityToolkit.Mvvm` for view-model properties and commands, plus Syncfusion DataForm and Inputs packages.

The model is not fixed in source; the configured Azure deployment provides it. `Microsoft.SemanticKernel` appears in the options file's imports but is not the active request path.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfDataForm` | Renders dynamically created fields and editors. |
| `SfTextInputLayout` | Hosts the free-form text editor. |
| `SfButton` | Starts form generation. |
| `SfBusyIndicator` | Indicates an active request. |

The text editor, generated field model, and page layout use standard .NET MAUI or sample code.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `Syncfusion.Maui.DataForm`, and `Syncfusion.Maui.Inputs`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

The service reads `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`, and `AZURE_OPENAI_KEY` from its process environment. Make sure the values are available to the running app, not only to a separate terminal. Mobile apps may need an appropriate development configuration or a backend rather than shell environment variables.

Do not commit credentials or package a long-lived API key in a distributed client. Use a secured backend for production. The sample reports service and parse errors to debug output; the current view model does not expose request failures as a visible error message.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/DataForm/Content_to_Form_Generation/DataFormAISolution/DataFormAISolution.csproj"
dotnet build "AI Solutions/DataForm/Content_to_Form_Generation/DataFormAISolution/DataFormAISolution.csproj" -f net10.0-android
```

Select another target only when its required workload and build host are available. Launch the app from Visual Studio or VS Code, enter a short example such as a name and age, select **Generate Form**, then review the generated fields.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `DataFormAISolution/AI/` | Azure options, service contract, and JSON generation. |
| `DataFormAISolution/Model/` | AI response and generated field models. |
| `DataFormAISolution/ViewModel/` | Request, busy state, and generated fields. |
| `DataFormAISolution/MainPage.xaml` | Input, action, loading indicator, and DataForm. |
| `DataFormAISolution/MainPage.xaml.cs` | Dynamic DataForm item construction and value mapping. |

If no form appears, check the app's environment values and debug output; a service exception is not currently shown as an in-page message. A JSON parse error means the response did not match the expected structure. See [Syncfusion DataForm](https://help.syncfusion.com/maui/dataform/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Entered text is sent to Azure OpenAI. Avoid real personal information, credentials, or confidential records. The model can misread values or select the wrong field type. Review and correct every generated field before saving or sharing it elsewhere.

## Limitations

- Only text, number, email, and phone field types are mapped by the page.
- There is no persistent storage, server submission, or file import.
- A model response can omit fields or misinterpret incomplete text.
- Request failures are written to debug output rather than shown in the page.
- Environment variables must be available to the app process; mobile deployment needs additional secure configuration.
- AI output is a draft and is not validated against a business schema.
