# AI-Assisted Education Forms with .NET MAUI DataForm

![Education forms in Syncfusion DataForm](DataForm_Windows.gif)

## Overview

This sample demonstrates adding education-history forms for a student profile. The user selects an education level, the app requests a JSON schema from Azure OpenAI, and an education card appears for review and editing with Syncfusion `SfDataForm`.

The sample is a focused integration demo. It supports a fixed set of education levels and uses predefined typed models for the displayed fields; it is not a general form designer or a student-record service.

## AI Capabilities

The Azure service is prompted to create an education form schema with field names, labels, types, required flags, ranges, and options. The supported selections are High School, Diploma, Associate Degree, Bachelor's Degree, and Master's Degree.

There is an important implementation boundary: the app parses the returned schema and uses its title, but the schema's returned field definitions are not mapped to the visible editors. The displayed editors are created from the local `EducationFormCatalog` and typed entry models for the selected level. The AI request therefore does not currently customize the field set shown in the DataForm.

## Key Features

- Show a student-information form with sample values.
- Select one of five education levels to add an education card.
- Request an education schema from Azure OpenAI.
- Edit the predefined fields for each selected level.
- Add multiple education entries, collapse cards, mark them done, or remove them.
- Show credential, generation, and validation messages in the UI.
- Validate the predefined form fields through DataForm metadata.

The app sends a small credential probe during startup. Generated education cards are held in memory for the current session; there is no save or export workflow.

## AI Workflow

```text
Select education level
          ↓
EducationFormViewModel starts generation
          ↓
Azure OpenAI returns a JSON schema
          ↓
Parse schema and take its title
          ↓
Build local typed entry for that level
          ↓
Display editable SfDataForm card
```

The request asks for a schema matching the selected education type. The service validates the JSON and rejects empty field sets. The service layer then creates a local typed POCO from the fixed catalog; the generated schema fields themselves are not applied to that POCO.

## AI Models and Services

`AzureOpenAiSchemaService` uses Azure OpenAI through `Azure.AI.OpenAI` 2.1.0 and requests JSON-object output. `AzureOpenAiOptions` loads endpoint, deployment, and key from the `AzureOpenAI` section of the embedded `appsettings.json`. `EducationFormService` coordinates generation and maps the selection to the local catalog. A mock service exists in the project, but the current `MauiProgram` registers the Azure service.

The configured deployment determines the model. The JSON schema is not a guarantee of a suitable form, and, as noted above, returned field definitions are currently not used by the UI.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfDataForm` | Displays the student information and each education entry. |
| `SfComboBox` | Lets the user select an education level. |

`DataFormProviderBehavior` supplies dropdown options for predefined fields. Other controls in the page use standard .NET MAUI layouts and buttons.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `Microsoft.Extensions.Configuration.Json`, `Syncfusion.Maui.Core`, and `Syncfusion.Maui.DataForm`. DataForm brings in `Syncfusion.Maui.Inputs` transitively for the `SfComboBox` used by this sample.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. iOS and Mac Catalyst require a supported macOS toolchain.

### Configure Azure OpenAI

Update the `AzureOpenAI` values in `DataForm_FormGenerator/DataForm_FormGenerator/appsettings.json`. The file is embedded into the app assembly, so a real API key placed there can be extracted from a distributed package. Keep real credentials out of source control and use a secured backend for production.

The current settings file contains placeholders. At startup, the app sends a small probe request and displays credential errors in the page when the endpoint, key, or deployment is invalid.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/DataForm/DataForm_FormGenerator/DataForm_FormGenerator/DataForm_FormGenerator.csproj"
dotnet build "AI Solutions/DataForm/DataForm_FormGenerator/DataForm_FormGenerator/DataForm_FormGenerator.csproj" -f net10.0-android
```

Use the Windows target on Windows, or the iOS and Mac Catalyst targets on macOS. Run the app, select an education level, review and edit the generated card, and use **Done** when finished. Add another level to create another card.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `DataForm_FormGenerator/Configuration/` | Azure OpenAI settings and validation. |
| `DataForm_FormGenerator/Services/` | Azure schema request, form coordination, and mock provider. |
| `DataForm_FormGenerator/Models/` | Schema, fixed education catalog, and typed entries. |
| `DataForm_FormGenerator/ViewModels/` | Student form and education-card state. |
| `DataForm_FormGenerator/Behaviors/` | DataForm dropdown option provider. |
| `DataForm_FormGenerator/appsettings.json` | Embedded Azure settings placeholders. |

For a connection error, verify the endpoint and the deployment name on the same Azure resource. If the generated title appears but the visible fields remain the catalog fields, that is the current implementation behavior. See [Syncfusion DataForm](https://help.syncfusion.com/maui/dataform/getting-started), [Syncfusion ComboBox](https://help.syncfusion.com/maui/combobox/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), and [Azure AI documentation](https://learn.microsoft.com/azure/foundry/).

## Responsible AI Considerations

The sample sends a selected education level to Azure OpenAI. It also displays a local student form prefilled with demonstration data. Do not replace that data with real student information in an unsecured test deployment. Review generated content and validation rules before using an education record.

## Limitations

- The AI-generated field definitions are parsed but are not used to create the visible editors.
- Visible forms come from a fixed catalog of five education levels and predefined POCOs.
- The sample does not save or submit the student profile or education history.
- The embedded settings file is not a secure location for a production API key.
- AI schema output and field titles can vary; user review remains necessary.
