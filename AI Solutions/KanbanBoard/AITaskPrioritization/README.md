# AI Task Prioritization with .NET MAUI Kanban

## Demo GIF

![AI task prioritization in Syncfusion Kanban](Kanban%20Board.gif)

## Overview

This sample demonstrates reordering task cards in Syncfusion `SfKanban` after an AI prioritization request. It includes a seeded project board with To Do, In Progress, Code Review, and Done columns. Select the AI action to reorder unfinished tasks, then continue managing cards on the board.

The sample is a control integration demo, not a project-management service. The task data is held in memory and there is no connection to an issue tracker or team database.

## AI Capabilities

The service sends active task titles, descriptions, and due dates to an Azure OpenAI chat deployment. The prompt asks for a JSON array of task titles ranked by urgency and business impact. The sample's prompt mentions dependencies, but the request does not include structured dependency data; the model cannot reliably evaluate actual task relationships.

Completed tasks are excluded from AI ranking and kept in their existing order after active tasks. If the response is empty, invalid, or takes longer than three seconds, the app sorts active tasks by due date instead.

## Key Features

- View seeded task cards in four Kanban columns.
- Request AI-based ordering of active tasks.
- Keep completed cards out of the active-task ranking.
- Use due-date sorting when AI output is unavailable or invalid.
- Drag and drop cards to manage workflow status.
- Show a short progress or completion message and a temporary visual emphasis on top tasks.

The sample changes only card order and indexes; it does not change task descriptions, due dates, or business status based on the model.

## AI Workflow

```text
Seeded Kanban cards
          ↓
Separate active and completed tasks
          ↓
Send active title, description, and due date
          ↓
Azure OpenAI returns ordered titles
          ↓
Parse response or sort by due date
          ↓
Reorder cards in SfKanban
```

The UI behavior disables the action during processing, fades the board, and restores it when ordering finishes. The returned array is used to sort the active cards. The completed cards are then appended in their previous order.

## AI Models and Services

`AzureOpenAIBaseService` creates an `AzureOpenAIClient` and adapts it to `Microsoft.Extensions.AI`'s `IChatClient`. The configured Azure deployment determines the model. Credentials are currently source-code placeholders in `AzureOpenAIBaseService.cs`; the sample does not load them from environment variables or a settings file.

The behavior uses a three-second timeout and falls back to local due-date sorting for empty, timed-out, or unparseable responses. In those cases the completion message still says prioritization completed, so the UI does not clearly distinguish AI ordering from fallback ordering.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfKanban` | Displays task cards across workflow columns and supports drag-and-drop. |
| `SfButton` | Starts AI prioritization. |

Card templates, status labels, and visual effects use standard MAUI views and sample view-model code.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment if testing the AI path.
- NuGet access to `Azure.AI.OpenAI`, `Microsoft.Extensions.AI.OpenAI`, `Syncfusion.Maui.Kanban`, and `Syncfusion.Maui.Buttons`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure the AI Service

For local experimentation, replace the endpoint, deployment, and key placeholders in `AITaskPrioritization/AzureOpenAIBaseService.cs` with values for your own Azure resource. Do not commit credentials or distribute a client containing a long-lived API key. Use a secured backend for production. The sample's due-date fallback works when the model response cannot be used, but source placeholders prevent a successful Azure request until configured.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/KanbanBoard/AITaskPrioritization/AITaskPrioritization/AITaskPrioritization.csproj"
dotnet build "AI Solutions/KanbanBoard/AITaskPrioritization/AITaskPrioritization/AITaskPrioritization.csproj" -f net10.0-android
```

Choose another target only when its workload and build host are available. Launch the app from Visual Studio or VS Code, review the sample cards, and select the AI action. Drag cards between columns to explore the Kanban interaction.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AITaskPrioritization/KanbanAIReorderBehavior.cs` | Builds the prompt, requests a ranking, and updates the board. |
| `AITaskPrioritization/AzureOpenAIBaseService.cs` | Azure client setup and chat request. |
| `AITaskPrioritization/CardDetails.cs` | Task-card data and display properties. |
| `AITaskPrioritization/ViewModel.cs` | In-memory sample tasks. |
| `AITaskPrioritization/MainPage.xaml` | Kanban columns and AI action. |

If the button reports invalid credentials, check the source placeholders and Azure resource values. If an AI result is not applied, the app may have timed out or received invalid JSON and sorted by due date instead. A Windows build can also fail on long repository paths; move the repository to a shorter path and rebuild. See [Syncfusion Kanban](https://help.syncfusion.com/maui/kanban-board/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), and [Azure AI documentation](https://learn.microsoft.com/azure/foundry/).

## Responsible AI Considerations

Task titles, descriptions, and due dates are sent to Azure OpenAI. Use demonstration or approved information only. Review the resulting order with the team; the model does not know unprovided dependencies, workload, or business context, and its ranking should not replace a project owner's decision.

## Limitations

- The sample uses a fixed in-memory task list and does not persist board changes.
- Structured task dependencies are not included in the AI request.
- The prompt requests task titles, so duplicate titles can make the returned order ambiguous.
- A three-second timeout or invalid response falls back to due-date ordering without a distinct fallback warning.
- Source-code credentials are placeholders and are not safe for production distribution.
- No task editing, team synchronization, or audit trail is implemented.
