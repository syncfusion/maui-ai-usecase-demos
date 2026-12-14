# Smart Vehicle Care

![Smart Vehicle Care demo](vehicle-care-demo.gif)

## Overview

Smart Vehicle Care is a .NET MAUI vehicle-management sample with maintenance and fuel records, schedules, dashboard insights, nearby places, and an AI assistant.

Users can keep vehicle data on-device, review spending, plan service, and ask questions using selected-vehicle context. Nearby discovery checks OpenStreetMap before using AI or labeled static sample places.

## AI Capabilities

### Vehicle Care Assistant

The assistant sends the selected vehicle's make, model, year, odometer, health score and label, last five service records, last five fuel entries, and next five reminders. The prompt asks for concise vehicle-specific advice. Starter suggestions cover service schedules, fuel efficiency, and vehicle health. Failed calls show an error message.

### Dashboard and Vehicle Insights

Dashboard intelligence requests three structured insights with title, subtitle, and severity. Vehicle health score is calculated in code; AI writes a two-sentence summary from the score, positive items, issues, and next step. Financial analysis compares fuel and maintenance spending in the latest 90 days with the prior 90 days and requests a trend, rupee amount detail, and one action.

If AI returns no usable result, dashboard insights, health summaries, and financial cards use local rule-based text. Missing configuration is shown in the UI.

### Nearby Places

Fuel and service searches try three Overpass servers in turn. If those fail and an API key is configured, Azure OpenAI can return 8–10 places within about 0.08 degrees as JSON with names, addresses, hours, and coordinates. Invalid entries are removed and map zoom hints are limited to 12–16. If AI is unavailable, curated sample places are used and labeled as sample data.

## Key Features

### Onboarding and Dashboard

The app loads saved data at startup and guides the user through creating a car or motorcycle. Users can instead explore with demo vehicles. The dashboard shows vehicle condition, odometer, service dates, monthly spend, health checklist, expenses, and recent activity.

### Vehicle Center

Maintenance and Schedule tabs show service and fuel records, expense charts, and reminders. Users can add or edit service, fuel, and schedule entries. The scheduler supports Month, Week, and Day views; a forecast estimates the next service date and mileage.

### Maps, Theme, and Sign Out

Nearby fuel stations and service centers appear on an OpenStreetMap map with selectable pins. Location permission is requested; denial uses a fixed default location. The app bar has a theme toggle next to the vehicle selector, and the sidebar (or bottom bar on mobile) has Sign out, which returns to the welcome page. AI credentials come from environment variables, not from the app. Vehicle records are JSON in `Preferences`.

### Responsive Navigation

At widths of 700 or more, the app uses side navigation; narrower windows use bottom navigation. Add-vehicle forms appear as a side drawer on desktop and a bottom sheet on mobile.

## AI Workflow

```text
Selected Vehicle and Stored Records
                 ↓
          ViewModel Prompt
                 ↓
         AzureOpenAIService
                 ↓
 Azure OpenAI Chat Completion
                 ↓
 Assistant, Dashboard, or Cost Insight
```

Nearby-place requests first query Overpass, then use Azure-generated places when configured, and otherwise show curated sample data.

## AI Models and Services

### Provider and Storage

`AzureOpenAIService` calls an OpenAI-compatible chat completions endpoint (Azure OpenAI, OpenAI, or another compatible API). It reads `API_ENDPOINT`, `API_KEY`, and `API_DEPLOYMENT_NAME` from environment variables. `VehicleDataService` manages vehicle records, and `ServiceCenterDataHelper` supports nearby place data.

All dates come from `AppClock`, which is fixed to 8 December 2026 so the demo data, overdue checks, and AI day counts stay the same on every run.

### Application Architecture

| Component | Purpose |
| --- | --- |
| Views and ViewModels | Dashboard, assistant, vehicle center, and forms. |
| `AzureOpenAIService` | Live chat and insight requests. |
| `VehicleDataService` | Vehicle, maintenance, fuel, and schedule data. |
| `ServiceCenterDataHelper` | Nearby place lookup and fallback data. |
| Models | Vehicle, marker, dashboard, and vehicle-center records. |

## Syncfusion Controls Used

- `SfAIAssistView` — vehicle chat.
- `SfScheduler` — service reminders.
- `SfMaps` — nearby place map.
- `SfDataGrid` — service, fuel, and activity records.
- `SfCartesianChart` — expenses.
- `SfTabView`, `SfPopup`, and `SfComboBox` — navigation and dialogs.
- `SfDatePicker`, `SfTimePicker`, `SfTextInputLayout` — schedule and entry forms.
- `SfLinearProgressBar`, `SfBusyIndicator`, and `SfButton` — progress and actions.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion packages referenced by `SmartVehicleCare.csproj`.
- Location permission and internet for nearby place lookup and maps.
- Azure OpenAI configuration for live AI; it is optional for sample data.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI and Licensing

Set these environment variables. Never put real keys in source code or commit them.

| Variable | Value |
| --- | --- |
| `API_ENDPOINT` | Your API base URL. For Azure OpenAI, use the resource host, for example `https://<resource>.openai.azure.com`; the `/openai/v1/` path is added automatically. Other compatible APIs use their base URL as given. |
| `API_KEY` | Your API key. |
| `API_DEPLOYMENT_NAME` | Your model or deployment name. |

- **Windows (persistent):** Open Windows Search, choose *Edit environment variables for your account*, add the three variables under User variables, then restart Visual Studio or your editor.
- **Windows (PowerShell, this session only):** `$env:API_ENDPOINT = "<endpoint>"`, `$env:API_KEY = "<key>"`, `$env:API_DEPLOYMENT_NAME = "<deployment>"`, then build and run from the same window.
- **Windows (Command Prompt, this session only):** `set API_ENDPOINT=<endpoint>`, `set API_KEY=<key>`, `set API_DEPLOYMENT_NAME=<deployment>`, then build and run from the same window.
- **macOS (persistent):** add `export API_ENDPOINT="<endpoint>"`, `export API_KEY="<key>"`, and `export API_DEPLOYMENT_NAME="<deployment>"` to `~/.zshrc`, run `source ~/.zshrc`, then start the editor from a new Terminal.
- **macOS (Terminal, this session only):** run the three `export` commands in the same Terminal window, then build and run from it.

Restart the IDE or editor after you add or change variables. Set `SYNCFUSION_LICENSE_KEY` before launch for license registration.

### Restore, Build, and Run

From `Use Case Samples/Smart Vehicle Care`:

```text
dotnet restore SmartVehicleCare.slnx
dotnet build SmartVehicleCare/SmartVehicleCare.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows. iOS and Mac Catalyst require macOS. Explore with sample vehicles or create a vehicle and enter records.

### Project Structure

`SmartVehicleCare/` contains `Behaviors/`, `Converters/`, `Helpers/`, `Models/`, `Services/`, `ViewModels/`, `Views/`, platform files, and resources.

### Troubleshooting and Documentation

- **AI unavailable:** Set `API_ENDPOINT`, `API_KEY`, and `API_DEPLOYMENT_NAME` as described above, then restart the app.
- **Sample places shown:** Grant location permission and check network; fallback places are labeled.
- **Records missing:** App data and preferences are local and may be cleared with app data.
- **License watermark:** Set `SYNCFUSION_LICENSE_KEY`.

Documentation: [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion Scheduler](https://help.syncfusion.com/maui/scheduler/getting-started), [Syncfusion Maps](https://help.syncfusion.com/maui/maps/getting-started), and [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/).

## Responsible AI Considerations

Prompts include vehicle details and service, fuel, or schedule records. Avoid unnecessary personal or location data. AI maintenance advice and vehicle-health summaries are not professional inspection or manufacturer guidance; verify issues with a qualified mechanic.

Nearby results and cost suggestions may be incomplete or inaccurate. Confirm place hours, service availability, and prices before traveling or making decisions.

## Limitations

- Live AI requires endpoint, key, and deployment configuration.
- Vehicle records are local JSON data without cloud sync.
- Clearing app data removes saved records.
- Nearby sample locations are not live inventory.
- Location denial uses a fixed Chennai location (13.0827, 80.2707).
- OpenStreetMap and Overpass depend on network availability.
- The app does not book service appointments.
