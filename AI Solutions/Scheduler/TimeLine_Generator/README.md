# AI Project Timeline with .NET MAUI Scheduler

![AI project timeline in Syncfusion Scheduler](AI-Powered-Smart-Project-Planning-Scheduler.gif)

## Overview

This sample demonstrates creating a draft project timeline from a short goal and displaying approved tasks in Syncfusion `SfScheduler`. Users can review the generated task names, dates, and descriptions, edit them, add or remove tasks, then apply the plan to a month view.

It is a control integration sample, not a project-management or calendar service. Generated plans and appointments are held in memory and are not saved to an account or external system.

## AI Capabilities

The prompt asks Azure OpenAI to turn a high-level objective into five to seven chronological tasks with a title, start date, end date, and description. It includes the current date and asks the model to interpret relative dates such as “next week” or “in 30 days.”

The service normalizes missing task names and descriptions, fills a missing start date with a near-future default, corrects end dates that are not later than start dates, and sorts tasks by start date. These checks do not confirm that a plan is feasible or that task durations are appropriate.

## Key Features

- Enter a project goal in a multiline editor.
- Request a dated timeline from Azure OpenAI.
- Review and edit task names, descriptions, and dates before applying.
- Add or remove tasks from the pending plan.
- Apply the reviewed tasks to a month-view Scheduler.
- Return to the review list to make further changes.
- Show a busy indicator while generating the plan.

The schedule is not updated until the user selects **Apply Scheduler**. The app does not create reminders or synchronize with a calendar.

## AI Workflow

```text
Project goal and current date
          ↓
Azure OpenAI requests 5–7 task records
          ↓
Parse JSON and normalize dates and text
          ↓
Review, edit, add, or remove pending tasks
          ↓
Apply the approved task list
          ↓
Display appointments in SfScheduler
```

Each task is copied into an editable pending list before it becomes a Scheduler appointment. The view model maps the reviewed task dates, names, and descriptions into Scheduler appointment objects.

## AI Models and Services

`AzureOpenAIPlannerService` uses `AzureOpenAIClient` and `OpenAI.Chat` with JSON-object response formatting. The project directly references `Microsoft.SemanticKernel` 1.80.1, whose Azure OpenAI connector brings in the SDK used by the service. The configured Azure deployment determines the model. `AzureOpenAIOptions` reads endpoint, deployment, and key from `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`, and `AZURE_OPENAI_KEY`.

The view model catches request failures and writes them to debug output. The current page does not display a dedicated error message for a failed or empty response, so a plan may simply not appear.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfScheduler` | Displays applied tasks in a month calendar view. |
| `SfButton` | Starts generation, applies a plan, and manages task actions. |
| `SfTextInputLayout` | Hosts the project goal and editable task fields. |
| `SfBusyIndicator` | Indicates that a timeline request is running. |

Text editors, date pickers, borders, and task review layouts combine standard MAUI controls with these Syncfusion components.

## Getting Started

### Prerequisites and Platforms

- .NET 10 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource and chat deployment.
- NuGet access to `Microsoft.SemanticKernel` 1.80.1, `Syncfusion.Maui.Scheduler`, `Syncfusion.Maui.Core`, and `Syncfusion.Maui.Buttons`.
- An authorized Syncfusion license where required for your use.

The project targets `net10.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net10.0-windows10.0.19041.0` on Windows. Apple targets require a supported macOS toolchain.

### Configure Azure OpenAI

The app reads the three environment variables when it creates `AzureOpenAIOptions`. Ensure they are available to the app process; mobile packaged apps may not inherit shell variables and need a suitable development configuration. Do not embed a production key in a distributed client. Use a secured backend for production.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Scheduler/TimeLine_Generator/SchedulerAISample/SchedulerAISample.csproj"
dotnet build "AI Solutions/Scheduler/TimeLine_Generator/SchedulerAISample/SchedulerAISample.csproj" -f net10.0-android
```

Select another supported target on its required build host. Launch the app, enter a goal such as planning a company event next month, and select **Generate Timeline**. Edit the proposed tasks, then choose **Apply Scheduler** to see them in the month view.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `SchedulerAISample/AIService/` | Azure options, planner service, and service contract. |
| `SchedulerAISample/Model/` | AI response and task models. |
| `SchedulerAISample/ViewModel/` | Plan review, task editing, and Scheduler appointment mapping. |
| `SchedulerAISample/MainPage.xaml` | Goal input, pending-task editor, and Scheduler. |
| `SchedulerAISample/MainPage.xaml.cs` | Page and Scheduler interactions. |

If the plan does not appear, verify all environment values and inspect the app's debug output for request failures. An empty or invalid JSON response is not shown as a visible error. See [Syncfusion Scheduler](https://help.syncfusion.com/maui/scheduler/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

The project goal is sent to Azure OpenAI. Do not include private plans, personal information, or confidential business details unless approved for the service. Check the generated dates, task order, and descriptions with a project owner before applying; model output is a draft, not a commitment.

## Limitations

- The prompt requests five to seven tasks but does not guarantee a useful or complete plan.
- Date normalization corrects basic data issues, not feasibility or dependencies.
- Generation errors are written to debug output rather than shown in the page.
- Plans and appointments are not persisted or synchronized with calendars.
- The sample does not provide reminders, participants, recurring events, or project tracking.
- Environment variables must be available to the running app; a client-side key is not production-safe.
