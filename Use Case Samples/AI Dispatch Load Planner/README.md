# AI Dispatch Load Planner

## Demo GIF

![AIDispatchLoadPlannerDemo](AIDispatchLoadPlannerDemo.gif)
>
> **Package Intake → Generate Dispatch Plan → Review AI Recommendations → Manual Adjustments → Approve Manifest → Export Results**

---

## Overview

AI Dispatch Load Planner is a .NET MAUI application that helps dispatchers create delivery plans by combining deterministic business rules with AI-powered planning recommendations.

The application enables logistics teams to assign packages to vehicles, organize delivery stop sequences, review operational constraints, and approve dispatch plans with full human oversight. While AI provides recommendations and planning insights, application logic validates every assignment, capacity limit, timing requirement, and approval condition before a plan can be finalized.

This approach reduces planning effort while ensuring that critical operational decisions remain under dispatcher control.

### Real-World Use Cases

- Fleet and delivery dispatch planning.
- Last-mile delivery operations.
- Shipment scheduling and route coordination.
- Human-reviewed AI planning workflows.
- Logistics optimization applications built with .NET MAUI.

### Benefits

- Reduces manual dispatch-planning effort.
- Improves planning consistency and efficiency.
- Prevents invalid vehicle assignments through business-rule validation.
- Maintains human oversight and final approval authority.
- Demonstrates responsible AI integration in enterprise applications.

---

## AI Capabilities

The application uses AI to generate dispatch-planning recommendations based on package requirements, vehicle availability, and operational constraints.

### AI Functions

- Suggests vehicle assignments for shipments.
- Recommends delivery stop sequences.
- Generates planning considerations and explanations.
- Produces structured JSON responses for deterministic processing.
- Provides alternative dispatch-plan suggestions while preserving dispatcher edits.

### Human-Controlled Decision Making

AI cannot:

- Approve dispatch plans.
- Modify assignments directly.
- Override business rules.
- Change dispatcher-approved decisions.
- Bypass validation workflows.

All AI-generated output is validated and reviewed before it can be used.

---

## Key Features

- AI-generated vehicle assignment recommendations.
- AI-suggested delivery stop ordering.
- Package and vehicle management.
- Capacity and utilization monitoring.
- Eligibility and timing validation.
- Human review and manual plan adjustments.
- Alternative plan generation.
- Operational alerts and exception handling.
- Search, filtering, grouping, and sorting.
- Excel export support.
- Print and PDF export capabilities.
- Responsive desktop and mobile layouts.
- Secure AI configuration management.

---

## AI Workflow

1. **Data Preparation**
   - The dispatcher reviews or updates packages and available vehicles.

2. **Dispatch Plan Request**
   - The user selects **Generate Dispatch Plan**.

3. **Context Construction**
   - The application creates a constrained request containing:
     - Eligible vehicles
     - Package information
     - Operational constraints
     - Protected dispatcher edits

4. **AI Processing**
   - The Azure OpenAI-compatible service generates:
     - Vehicle assignments
     - Delivery stop sequences
     - Planning explanations

5. **Response Validation**
   - The application validates:
     - Package coverage
     - Vehicle eligibility
     - Capacity limits
     - Stop numbering
     - Dispatcher-protected assignments

6. **Plan Review**
   - The validated plan is presented along with:
     - Capacity utilization
     - Timing calculations
     - Operational alerts
     - AI recommendations

7. **Manual Adjustments**
   - Dispatchers can:
     - Reassign shipments
     - Reorder delivery stops
     - Review alternatives
     - Resolve validation issues

8. **Approval**
   - After all validation checks pass, the dispatcher approves the plan and generates the final read-only manifest.

---

## AI Models and Services

### AI Service

The application integrates with an Azure OpenAI-compatible Chat Completions endpoint.

### Purpose

- Generate dispatch-plan recommendations.
- Produce structured JSON responses.
- Explain planning decisions and trade-offs.
- Suggest alternative delivery plans.

### Required AI Configuration

| Setting | Description |
|----------|-------------|
| Endpoint | Azure OpenAI-compatible API endpoint |
| API Key | Authentication credential |
| Deployment/Model | Chat-completions model deployment |

### Example Configuration

| Setting | Example |
|----------|-----------|
| Endpoint | `https://your-resource.openai.azure.com/openai/v1` |
| Deployment | `gpt-4o-mini` |

### AI Response Handling

The application:

- Parses AI responses as structured JSON.
- Rejects invalid or incomplete results.
- Preserves existing data during failures.
- Does not fabricate plans when AI is unavailable.
- Requires successful validation before displaying recommendations.

---

## Syncfusion Controls Used

| Control | Purpose |
|----------|---------|
| **SfListView** | Displays package, vehicle, and shipment collections |
| **SfDataGrid** | Displays approved manifests with grouping, sorting, filtering, and export support |
| **SfSegmentedControl** | Switches views and applies route filters |
| **SfLinearGauge** | Visualizes vehicle weight and volume utilization |
| **SfPopup** | Provides desktop editing and review dialogs |
| **SfBottomSheet** | Provides mobile editing and review experiences |
| **SfBusyIndicator** | Displays AI processing states |
| **SfShimmer** | Displays loading placeholders during processing |

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- .NET MAUI workload
- Visual Studio 2026 with .NET MAUI support
- Android SDK and JDK for Android builds
- Apple tooling for iOS and Mac Catalyst
- Syncfusion MAUI packages
- Azure OpenAI-compatible endpoint and credentials

### Install .NET MAUI Workload

```powershell
dotnet workload install maui
```

### Configure AI

The application supports the following environment variables:

| Variable | Required | Description |
|-----------|-----------|-------------|
| `AIDISPATCH_ENDPOINT` | Yes | Azure OpenAI-compatible endpoint |
| `AIDISPATCH_API_KEY` | Yes | API key |
| `AIDISPATCH_DEPLOYMENT` | Yes | Deployment or model name |
| `SYNCFUSION_LICENSE_KEY` | No | Syncfusion license key |

### Configure Environment Variables

```powershell
$env:AIDISPATCH_ENDPOINT = "https://your-resource.openai.azure.com/openai/v1"

$env:AIDISPATCH_API_KEY = "<your-key>"

$env:AIDISPATCH_DEPLOYMENT = "gpt-4o-mini"

$env:SYNCFUSION_LICENSE_KEY = "<your-syncfusion-key>"
```

### Build and Run

#### Windows

```powershell
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj `
-t:Run `
-f net10.0-windows10.0.19041.0
```

#### Android

```powershell
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj `
-f net10.0-android `
-t:Run
```

#### iOS

```powershell
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj `
-f net10.0-ios
```

#### Mac Catalyst

```powershell
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj `
-f net10.0-maccatalyst
```

### Usage

1. Configure AI credentials.
2. Review package and vehicle information.
3. Select **Generate Dispatch Plan**.
4. Review AI recommendations and operational alerts.
5. Make manual adjustments if necessary.
6. Approve the dispatch plan.
7. Export or print the final manifest.

---

## Responsible AI Considerations

### Human Oversight

- AI acts as a recommendation system only.
- Dispatchers retain complete decision-making authority.
- Human approval is required before a plan becomes official.
- AI cannot directly modify approved plans.

### Privacy and Data Protection

- Credentials are stored using .NET MAUI `SecureStorage`.
- Sensitive information should not be committed to source control.
- Only necessary planning data is sent to the AI provider.

### Accuracy and Validation

- All AI-generated assignments are validated using deterministic C# business rules.
- Capacity, timing, and eligibility are recalculated independently.
- Invalid AI responses are rejected entirely.
- AI suggestions never bypass operational validations.

### Security

- API keys are not logged.
- Saved credentials remain hidden after storage.
- Environment variables and secure storage are supported.
- Approval is possible only after successful validation.

### Transparency

- AI-generated recommendations are clearly identified.
- Planning considerations are displayed for review.
- Operational alerts highlight issues before approval.

---

## Limitations

### Application Limitations

- Uses local seed data and does not connect to a backend system.
- Real-time traffic and mapping services are not integrated.
- Multi-user collaboration is not supported.
- Plans are session-based and intended for sample demonstration purposes.

### AI Limitations

- Recommendations depend on the quality of input data.
- Responses may vary between requests.
- AI cannot guarantee globally optimal routing decisions.
- Network connectivity is required for plan generation.
- Unsupported or malformed responses are rejected.
- Planning is limited to the data provided in the request context.
- AI cannot approve plans or override business rules.

### Operational Limitations

- Capacity calculations depend on accurate package and vehicle data.
- External logistics platforms are not integrated.
- AI request timeout is fixed at two minutes.
- Offline AI planning is not supported.

---
```**Supported Platforms**

- Android
- iOS
- Windows
- macOS (Mac Catalyst)
```