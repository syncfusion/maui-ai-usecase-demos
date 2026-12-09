# AI Dispatch Load Planner

A .NET MAUI sample that uses AI to suggest vehicle assignments and delivery stop order while keeping validation and final approval under dispatcher control.

## Overview

The sample helps dispatchers plan deliveries from a package manifest and a fleet of available vehicles. It combines deterministic C# rules with Azure OpenAI-compatible chat completions: AI suggests a plan and explains planning considerations, while C# validates every assignment, calculates operational facts, and prevents unsafe plans from being approved.

- **What the sample does:** Loads package and vehicle data, generates a dispatch plan, supports review and manual changes, and produces an approved read-only manifest.
- **Who it is for:** Dispatch coordinators, logistics product teams, and developers evaluating human-controlled AI workflows in .NET MAUI.
- **AI capability:** Structured JSON generation, constrained planning suggestions, and short natural-language explanations.
- **User outcome:** A dispatcher receives a suggested plan, understands its trade-offs, resolves blocking issues, and approves a reliable manifest.

## Key Features

- AI-generated vehicle assignments and delivery stop order.
- C# eligibility, capacity, timing, and approval validation.
- Human review with reassignment, stop reordering, and future-dispatch actions.
- Alternative-plan generation that preserves dispatcher edits.
- Capacity gauges, operational alerts, and planning considerations.
- Search, sort, filter, grouping, Excel export, and PDF print for the final manifest.
- Responsive desktop and phone layouts using the same ViewModels.

## AI Flow

1. The dispatcher enters or edits packages and vehicles, then selects **Generate Dispatch Plan**.
2. The app builds constrained context containing only eligible vehicles, validated data, and protected dispatcher edits.
3. The Azure OpenAI-compatible service processes the request and returns JSON.
4. The app parses and validates the response, including package coverage, allowed vehicles, stop numbering, and pinned edits.
5. The validated suggestion is rendered in the dispatch-plan review UI; capacity, timing, and alerts are calculated by C#.
6. On missing credentials, network errors, timeouts, or invalid output, the app keeps the current data unchanged and offers configuration or retry behavior.

## Controls Used

- `SfListView` — Displays package, vehicle, and shipment lists.
- `SfDataGrid` — Displays the approved manifest with grouping, sorting, filtering, and export support.
- `SfSegmentedControl` — Switches between package and vehicle views and applies route filters.
- `SfLinearGauge` — Visualizes vehicle weight and volume utilization.
- `SfPopup` — Presents centered dialogs on desktop layouts.
- `SfBottomSheet` — Presents the same editing and review content on phone layouts.
- `SfBusyIndicator` and `SfShimmer` — Communicate AI processing and local loading states.

## Architecture

The sample is a single .NET MAUI application with an in-memory dispatch session and local seed data. Data flows from the intake views into ViewModels and domain services, through the AI request/validation pipeline, and back into review and manifest views.

- **Views / Pages:** Intake, AI configuration, plan review, approval, and manifest pages.
- **ViewModels:** Coordinates user actions, state transitions, commands, and responsive presentation.
- **AI services:** Builds constrained prompts, calls the chat-completions endpoint, validates JSON, and formats AI explanations.
- **Domain services:** Enforces eligibility, capacity, timing, plan, and approval rules.
- **Models:** Packages, vehicles, assignments, dispatch plans, alerts, and session state.
- **Supporting UI components:** Capacity gauges, state chips, alerts, modal surfaces, export services, and secure-storage adapters.
- **Data source:** `AIDispatchLoadPlanner\Resources\Raw\dispatch-seed.json`; there is no backend.

## Prerequisites

- .NET 10 SDK.
- .NET MAUI workload: `dotnet workload install maui`.
- Visual Studio 2026 with the .NET MAUI workload, or the equivalent .NET SDK tooling.
- Android SDK and JDK for Android builds. Visual Studio can install these dependencies.
- Apple tooling and a macOS build machine for iOS or Mac Catalyst.
- Syncfusion MAUI packages. A Syncfusion Community, trial, or commercial license may be required; without a license, controls can display a license banner.
- An Azure OpenAI or compatible chat-completions endpoint, API key, and model deployment for live AI planning.

## AI Configuration

The app accepts an Azure OpenAI-compatible endpoint. The endpoint should normally end in `/openai/v1`; the app appends `/chat/completions` and sends the deployment name as the model. Credentials are entered from **Configure AI** and stored through .NET MAUI `SecureStorage`.

### Default Behavior

- **AI planning:** Real cloud AI service when credentials are configured.
- **Local/offline logic:** Package data, eligibility, capacity, timing, alerts, response validation, and approval rules are deterministic C# logic.
- **Mock AI:** No mock AI provider is included.
- If AI is unavailable, the app does not fabricate a plan; it preserves the current session and shows an actionable error.

### Environment Variables / Secrets

| Variable | Required | Description |
|---|---:|---|
| `AIDISPATCH_ENDPOINT` | yes | Azure OpenAI-compatible endpoint, for example `https://your-resource.openai.azure.com/openai/v1`. |
| `AIDISPATCH_API_KEY` | yes | API key for the configured AI endpoint. |
| `AIDISPATCH_DEPLOYMENT` | yes | Model or deployment name, for example `gpt-4o-mini`. |
| `SYNCFUSION_LICENSE_KEY` | no | Syncfusion license key used to remove the license banner where required. |

On Windows and Mac Catalyst, the first launch can import the three `AIDISPATCH_*` values into secure storage. On mobile platforms, configure the values in the app because process environment variables are not available. The AI request timeout is fixed at two minutes in the AI client.

## Notes

- Do not commit keys to source control.
- Use environment variables, user secrets, or platform secure storage.
- The API key is not logged or shown again after it is saved.
- If AI configuration is missing, package and vehicle editing remain available, but plan generation is disabled until configuration is completed.
- Invalid AI responses are rejected as a whole; they never partially update the dispatch session.

## Run

Run these commands from `Use Case Samples\AI Dispatch Load Planner`.

```powershell
# Configure live AI and Syncfusion licensing for the current PowerShell session.
$env:AIDISPATCH_ENDPOINT = "https://your-resource.openai.azure.com/openai/v1"
$env:AIDISPATCH_API_KEY = "<your-key>"
$env:AIDISPATCH_DEPLOYMENT = "gpt-4o-mini"
$env:SYNCFUSION_LICENSE_KEY = "<your-syncfusion-key>"

# Build and run on Windows.
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj -t:Run -f net10.0-windows10.0.19041.0

# Build and run on Android.
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj -f net10.0-android -t:Run

# Build for iOS or Mac Catalyst on macOS.
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj -f net10.0-ios
dotnet build AIDispatchLoadPlanner\AIDispatchLoadPlanner.csproj -f net10.0-maccatalyst
```

## Output

The UI presents a three-stage workflow:

1. **Package Intake** — Review and edit packages and vehicles.
2. **Dispatch Plan Review** — Inspect AI suggestions, capacity, timing, alerts, and alternatives; make human-controlled changes.
3. **Approved Dispatch Plan** — View a read-only manifest grouped by vehicle and export or print it.

Suggested visual summary: a responsive logistics dashboard with package cards, a vehicle-capacity rail, blocking and warning alerts, review dialogs, and a grouped final manifest.

![AIDispatchLoadPlannerDemo](AIDispatchLoadPlannerDemo.gif)

## Project Structure

- `Views\` — Intake, review, approval, configuration, dialogs, and reusable UI components.
- `ViewModels\` — Presentation logic, commands, workflow state, and responsive layout state.
- `Models\` — Package, vehicle, route, assignment, plan, alert, and session data structures.
- `Services\` — Dispatch rules, capacity and timing calculations, session management, navigation, and export services.
- `Services\Ai\` — AI configuration, request construction, chat client, response validation, and planning orchestration.
- `Helpers\` — Secure storage, environment import, Syncfusion licensing, export, and platform helpers.
- `Resources\` — Seed JSON, fonts, icons, splash assets, and styles.
- `AIDispatchLoadPlanner.csproj` — .NET MAUI project and Syncfusion package references.

## Troubleshooting

**Issue 1: Missing AI configuration**

**Cause:** Required endpoint, key, or deployment values are not set.

**Fix:** Select **Configure AI**, enter the values, save them, and retry plan generation.

**Issue 2: Build or workload errors**

**Cause:** The .NET SDK, MAUI workload, Android SDK/JDK, Apple tooling, or package version is missing or incompatible.

**Fix:** Verify .NET 10, install `dotnet workload install maui`, and confirm platform-specific tooling.

**Issue 3: AI response is unexpected or rejected**

**Cause:** The endpoint, deployment, prompt response, or JSON contract is incompatible.

**Fix:** Confirm the endpoint uses the expected `/openai/v1` format, the deployment supports chat completions and JSON output, then retry.

**Issue 4: Approval is disabled**

**Cause:** The plan contains blocking issues such as an over-capacity vehicle or a late Express shipment.

**Fix:** Follow the blocking alert, reassign or reorder the shipment, and recalculate before approving.

**Issue 5: Syncfusion license banner appears**

**Cause:** A valid Syncfusion license key has not been registered.

**Fix:** Set `SYNCFUSION_LICENSE_KEY` before starting the app, or use an applicable Community or trial license.

## Security and Privacy Notes

- Never hard-code or commit AI credentials.
- Store secrets with .NET MAUI `SecureStorage` or an equivalent secure mechanism.
- Send only the package, vehicle, and planning context needed for the request.
- Treat package notes as untrusted text; the app cleans and limits them before sending them to AI.
- Do not send personal or unnecessary sensitive data to the AI provider.
- AI output is displayed as a suggestion and cannot directly change data or approve a plan.
- C# recalculates all numeric facts and validates all assignments before the result is used.
- Review the provider, endpoint, retention, and external API policies before using real operational data.

## Supported Platforms

- Android
- iOS
- Windows
- macOS (Mac Catalyst)

## License

This sample is provided under the repository's applicable license and vendor terms. No repository `LICENSE` file was found alongside this sample; verify the repository licensing terms before redistribution. Syncfusion controls and any AI provider are subject to their own licenses and service terms.
