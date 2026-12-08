# AI-Powered Process Diagram Drafting with .NET MAUI Diagram

![Diagram Drafting Demo](DiagramDraftingDemo.gif)

## Overview

This sample demonstrates turning a short business-process description into an editable flowchart draft using Syncfusion `SfDiagram`. The page provides a text editor, **Generate Draft** and **Discard** actions, a status area, and a diagram surface.

The sample is a single-screen control integration demo, not a workflow engine. It extracts a small structured representation from text and draws it for review; it does not execute, publish, or connect the process to another system.

## AI Capabilities

Azure OpenAI is prompted to return a JSON object containing a title, nodes, connectors, and warnings. Supported node types are Start, Process, Decision, and End. The response is checked for required values, unique identifiers, supported types, and references to existing nodes before rendering.

The model is explicitly told not to generate diagram coordinates. The app computes the layout and builds diagram shapes and connectors itself. This keeps placement under application control but does not guarantee that the extracted steps or branches reflect the real process.

## Key Features

- Start with an editable example process description.
- Generate a structured workflow draft.
- Display a title and warnings with the diagram.
- Render start, process, decision, and end shapes.
- Draw labeled directional connectors.
- Discard the current draft or cancel an in-progress request.
- Reject responses that exceed local limits or have invalid references.

The input is limited to 1,500 characters. The validator limits the response to 20 nodes, 6 decision nodes, 30 connectors, 60 characters per node label, and 30 characters per connector label.

## AI Workflow

```text
Process description
        ↓
Azure OpenAI workflow extraction
        ↓
JSON nodes, connectors, title, and warnings
        ↓
WorkflowResponseValidator
        ↓
DiagramDraftBuilder calculates layout
        ↓
SfDiagram renders editable draft
```

The view model coordinates the request, checks the response, and builds the draft. The page keeps its `SfDiagram` instance and applies the new nodes and connectors to it. On Android the page uses a vertical scroll layout; other targets adapt the input and diagram layout to the available width.

## AI Models and Services

`AzureOpenAIWorkflowExtractionService` sends a chat-completion request with JSON-object response formatting. The payload includes the process description and a system prompt defining the response shape. `WorkflowResponseValidator` checks limits and references; `DiagramDraftBuilder` maps the validated models to Syncfusion nodes and connectors and calculates positions.

The model is selected by the configured Azure deployment. The app does not use a model to determine layout geometry.

## Integrating Azure AI

For the Azure OpenAI prerequisites and the configuration steps, see [Prerequisites and Platforms](#prerequisites-and-platforms) and [Configure Azure OpenAI](#configure-azure-openai). This section covers only the integration code.

### GetResultsFromAI

`GetResultsFromAI` in `Sample/AIProcessDiagramDrafting/Services/AzureOpenAIWorkflowExtractionService.cs` (class `AzureOpenAIWorkflowExtractionService`) is the only method that sends the process description to Azure OpenAI. It:

1. Validates that the description is not blank, then builds a POST request to the chat-completions URI from `GetChatCompletionsUri()` with the `api-key` header.
2. Sends the system prompt and the description with `temperature` 0, a 2,048-token completion limit, and JSON-object response formatting.
3. Sends the request on a shared `HttpClient` with the caller's cancellation token. Transport failures and non-success HTTP status codes throw `InvalidOperationException`; the method has no built-in timeout.
4. Reads the first choice's message content, trims any code fences or text outside the outermost `{` and `}`, and deserializes it into `WorkflowResponse` with case-insensitive property names.
5. Throws `InvalidOperationException` for an empty or invalid workflow JSON, with no raw-text fallback. A response body that is not JSON, or lacks `choices`, is not wrapped and surfaces as a `JsonException`, `KeyNotFoundException`, or `ArgumentOutOfRangeException`.

```csharp
public async Task<WorkflowResponse> GetResultsFromAI(string processDescription, CancellationToken cancellationToken = default)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(processDescription);

    var request = new HttpRequestMessage(HttpMethod.Post, GetChatCompletionsUri());
    request.Headers.TryAddWithoutValidation("api-key", ApiKey);

    var payload = new
    {
        model = DeploymentName,
        messages = new object[]
        {
            new { role = "system", content = SystemPrompt },
            new { role = "user", content = processDescription }
        },
        temperature = 0f,
        max_completion_tokens = 2048,
        response_format = new { type = "json_object" }
    };

    request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

    HttpResponseMessage response;
    try
    {
        response = await HttpClient.SendAsync(request, cancellationToken);
    }
    catch (HttpRequestException ex)
    {
        throw new InvalidOperationException($"Azure OpenAI request failed: {ex.Message}", ex);
    }

    using (response)
    {
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Azure OpenAI request failed: HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {responseBody}");
        }

        using var responseDocument = JsonDocument.Parse(responseBody);
        var content = responseDocument.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        var json = ExtractJsonPayload(content);

        try
        {
            return JsonSerializer.Deserialize<WorkflowResponse>(json, JsonOptions)
                ?? throw new InvalidOperationException("Azure OpenAI returned an empty workflow response.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Azure OpenAI returned an invalid workflow response.", ex);
        }
    }
}
```

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfDiagram` | Displays the generated flowchart nodes and connectors. |

The editor, action buttons, borders, and status labels use standard .NET MAUI controls.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Azure.AI.OpenAI` and `Syncfusion.Maui.Diagram`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. iOS and Mac Catalyst require a supported macOS toolchain.

### Configure Azure OpenAI

To configure Azure OpenAI, replace the `Endpoint`, `DeploymentName`, and `ApiKey` values in `Sample/AIProcessDiagramDrafting/Services/AzureBaseService.cs` with your endpoint, deployment name, and API key. These three values are hard-coded; setting environment variables with the same names will not configure them. `AZURE_OPENAI_API_VERSION` is read from the environment.

Do not commit credentials or embed a production key in the app. A deployed app should call a secured backend.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Diagram/Sample/AIProcessDiagramDrafting/AIProcessDiagramDrafting.csproj"
dotnet build "AI Solutions/Diagram/Sample/AIProcessDiagramDrafting/AIProcessDiagramDrafting.csproj" -f net10.0-android
```

Choose another supported target on its required build host. After launching the app from Visual Studio or VS Code, review the sample description, select **Generate Draft**, and inspect the resulting diagram and warnings. Use **Discard** to clear it.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `Sample/AIProcessDiagramDrafting/Models/` | Workflow response, nodes, connectors, and limits. |
| `Sample/AIProcessDiagramDrafting/Services/` | Azure request, response validation, and diagram builder. |
| `Sample/AIProcessDiagramDrafting/ViewModels/` | Input, status, cancellation, and draft state. |
| `Sample/AIProcessDiagramDrafting/ProcessDiagramPage.xaml` | Input and diagram host layout. |
| `Sample/AIProcessDiagramDrafting/ProcessDiagramPage.xaml.cs` | Creates and updates the `SfDiagram` instance. |

If generation fails, check the service configuration and the status message. Invalid JSON, unsupported nodes, or references to missing nodes are rejected. See [Syncfusion Diagram](https://help.syncfusion.com/maui/diagram/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Process text is sent to Azure OpenAI. Do not include confidential business procedures, security details, or personal data unless approved for that service. Treat the output as a draft: check every step, decision, branch label, and warning with a process owner before using it.

## Limitations

- The endpoint, deployment, and key are not loaded from the documented environment-variable names, so service setup is currently incomplete.
- The model can omit, invent, or misinterpret process steps despite the prompt and validator.
- Validation checks response shape and limits, not business correctness or complete graph reachability.
- Diagrams are not executed, saved, published, or exported by this sample.
- The app has no production credential broker or persisted process history.
