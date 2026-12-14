# Smart Daily Decision Companion

![Smart Daily Decision Companion Demo](SmartDailyDecisionDemo.gif)

## Overview

Smart Daily Decision Companion is a responsive .NET MAUI task-planning sample. It groups tasks into Do Today, Postpone, and Watch, then uses Azure OpenAI to provide workload analysis and task-level insights.

Users can review a recommendation, accept it, or postpone a task. The Today and Insights tabs share task state and adapt between mobile and desktop layouts.

## AI Capabilities

### Workload and Focus

The app sends Do Today task topics and descriptions for complexity and overall pressure analysis. The model is asked for JSON containing each task's complexity, a pressure label, and a tip. Invalid JSON falls back to simple text matching for high or low; an empty response leaves the default Medium Pressure label.

Focus analysis estimates the total time for Do Today tasks. Replies such as `2h` or `30m` are parsed. If parsing fails, local estimates are 30 minutes for Low, 60 for Medium or unknown, and 120 for High complexity, rounded to 30 minutes. An empty Do Today list yields zero hours without an AI call.

### Task Recommendations

The model ranks Do Today tasks using topic, description, and deadline. Results match tasks by exact topic, then partial topic. Unmatched tasks are appended in original order. If the call fails or returns no text, the first Do Today task becomes the recommendation.

### Task Insights and Stale Responses

Selecting a task starts parallel analyses for urgency, importance, positive momentum, delay risk, and mentorship. Prompts include the task and Do Today context. Mentorship compares priority, deadline, complexity, dependencies, and an assumed eight-hour workday.

Selection versions prevent old replies from replacing the current task's insights. Loading and failure messages vary by card. Credential validation runs once at startup; invalid credentials stop list-level analyses, while per-task requests may still be attempted.

## Key Features

### Today Planning

The app starts with ten seeded tasks. Due-today or overdue items go to Do Today; tasks due within seven days go to Postpone; later or undated tasks go to Watch. Lists show project-type icons, topic, and description. The summary shows date, pressure, task count, meeting count, focus estimate, and deadline count.

### Adding and Managing Tasks

The Add Task dialog collects topic, description, deadline, project type, and priority. Topic is required; blank priority defaults to Medium. Tasks are sorted by deadline. Tasks are held in memory and are lost when the app closes.

### Insights and Actions

Selecting a task opens Insights with recommendation, mentorship, urgency, importance, momentum, and delay risk cards. Accept moves a task to the top of Do Today; Postpone moves it to the Postpone list. With no selection, actions apply to the next task in the recommendation queue.

### Adaptive Layout

Android and iOS stack the lists in one column. Windows and Mac Catalyst use desktop columns. The view model and task templates are shared.

## AI Workflow

```text
Task List or Selected Task
             ↓
      MainViewModel Prompt
             ↓
       AzureAIService
             ↓
 Azure OpenAI Chat Completion
             ↓
  Parsed Workload or Insights
             ↓
       Today and Insights UI
```

`MainPage.OnAppearing` validates credentials, after which task actions build prompts, send requests, parse the results, and update the view model.

## AI Models and Services

### Provider and Response Handling

`IAzureAIService`, `AzureBaseService`, and `AzureAIService` call Azure OpenAI chat completions. A concise system message is used, and replies are limited to 2,500 tokens. Prompts request JSON for workload data and plain text for insights.

Local logic estimates focus time and supplies a first-task recommendation when ranking fails. Other cards show their own loading or failure text rather than a universal fallback.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MainPage` | Today lists and Insights UI. |
| `MainViewModel` | Task state, prompts, analysis, and actions. |
| `TaskItem` | Task topic, deadline, priority, and analysis data. |
| `IAzureAIService` and Azure services | Credential validation and chat requests. |
| `MauiProgram` | Registers the view model, service, and page. |

## Syncfusion Controls Used

- `SfListView` — Do Today, Postpone, and Watch lists.
- `SfTabView` — Today and Insights tabs.
- Syncfusion MAUI Core — shared control registration and resources.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion Core, ListView, and TabView packages.
- Azure OpenAI endpoint, deployment, and API key.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI

Replace credential placeholders in `Services/AzureBaseService.cs`:

| Constant | Purpose |
| --- | --- |
| `endpoint` | Absolute Azure OpenAI endpoint, including trailing slash. |
| `deploymentName` | Deployed chat model. |
| `key` | Azure OpenAI API key. |
| `apiVersion` | API version used by the service. |

`ValidateCredentialAsync` sends a lightweight request and caches its result. Do not commit credentials.

### Restore, Build, and Run

From `Use Case Samples/Smart Decision Companion/SmartDailyDecisionCompanion`:

```text
dotnet restore SmartDailyDecisionCompanion/SmartDailyDecisionCompanion.csproj
dotnet build SmartDailyDecisionCompanion/SmartDailyDecisionCompanion.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows. iOS and Mac Catalyst require macOS.

### Project Structure

The solution contains `SmartDailyDecisionCompanion/` with `Models/`, `Services/`, `ViewModels/`, `Platforms/`, `Resources/`, `MainPage.xaml`, and `MauiProgram.cs`.

### Troubleshooting and Documentation

- **Credential alert:** Replace all Azure placeholders.
- **Insights fail:** Check endpoint, deployment, key, and network access.
- **Stale result disappears:** The app intentionally ignores responses for a previous selection.
- **License watermark:** Register a valid Syncfusion license in `MauiProgram.cs`.

Documentation: [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), [.NET MAUI](https://learn.microsoft.com/dotnet/maui/), and [Syncfusion MAUI Controls](https://help.syncfusion.com/maui/introduction/overview).

## Responsible AI Considerations

Task topics, descriptions, deadlines, and priorities are sent to Azure OpenAI. Avoid confidential work or personnel information. Recommendations are decision support, not authoritative instructions.

The prompts assume an eight-hour workday, and local focus fallbacks use fixed durations. Review AI insights against actual deadlines, dependencies, and workload before acting.

## Limitations

- Tasks are seeded and are not persisted.
- Live analyses require valid Azure credentials.
- Provider replies may not follow the requested JSON or text format.
- Focus estimates use fixed complexity-based durations when parsing fails.
- Stale analyses are discarded when task selection changes.
- The app has no cloud sync or completed-task history.
