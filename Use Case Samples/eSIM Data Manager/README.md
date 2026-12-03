# eSIM Data Manager: eSIM Lifecycle Management with .NET MAUI

![eSIM Data Manager Demo](esim-data-manager-demo.gif)

## Overview

eSIM Data Manager is a local-only .NET MAUI sample that demonstrates a complete eSIM lifecycle using Syncfusion controls and an in-memory data store. Users can browse plans, simulate purchases, install and activate eSIM profiles, top up data packages, view activation QR codes, and monitor data usage through interactive dashboards.

The sample showcases how multiple Syncfusion .NET MAUI controls can work together within a Shell-based MVVM application without requiring carrier integrations, payment gateways, cloud storage, or external services.

## Features

- View active eSIM details, remaining data balance, validity information, and usage statistics from a dashboard.
- Monitor seven-day usage trends and average daily consumption with interactive charts.
- Browse eSIM plans using search, destination shortcuts, coverage filters, network filters, quota filters, duration filters, and sorting options.
- Simulate purchasing an eSIM plan through a local purchase workflow.
- Install and activate profiles from the Ready-to-Install section.
- Manage Active, Ready-to-Install, and Expired profiles through tabbed navigation.
- Purchase additional data using predefined top-up packages.
- View activation QR codes and copy ICCID, SM-DP+ address, and activation codes.
- Demonstrate end-to-end state management using MVVM and a centralized in-memory data store.
- Explore multiple Syncfusion controls working together in a realistic multi-page application.

## Controls Used

- Controls appear throughout both XAML and code-behind implementations.
- `SfRadialGauge` - Displays active-profile data consumption on the dashboard.
- `SfLinearProgressBar` - Visualizes consumed and remaining data across profiles.
- `SfCartesianChart` - Renders the seven-day usage trend and average usage overlay.
- `SfTabView` with `SfListView` - Organizes Active, Ready-to-Install, and Expired profiles.
- `SfComboBox` - Provides Network, Quota, Duration, and Sort filtering options.
- `SfSegmentedControl` - Switches between coverage categories.
- `SfChip` - Provides quick destination selection shortcuts.
- `SfBarcodeGenerator` - Generates QR codes for eSIM activation workflows.
- `SfButton` - Provides navigation and action commands throughout the application.

## Platforms

`eSIMDataManager.csproj` declares the following target frameworks:

| Platform | Target Framework |
|-----------|------------------|
| Android | `net10.0-android` |
| iOS | `net10.0-ios` |
| Mac Catalyst | `net10.0-maccatalyst` |
| Windows | `net10.0-windows10.0.19041.0` |

## Quick Start and Setup

### Requirements

- .NET 10 SDK.
- .NET MAUI workload.

```bash
dotnet workload install maui
```

- Visual Studio 2022 17.13 or later with .NET MAUI support, or Visual Studio Code configured for .NET MAUI development.
- Platform-specific SDKs, emulators, simulators, or devices required for the selected target.
- Syncfusion MAUI NuGet packages referenced by the project (version `34.2.6`).

### Project and Configuration

1. Open `eSIMDataManager/eSIMDataManager.slnx`.
2. Restore all NuGet packages.
3. Select a supported target framework and device.
4. Build and launch the application.
5. Browse plans, activate profiles, open activation QR codes, perform top-ups, and monitor usage data.

### Run from Command Line

Android:

```bash
dotnet build eSIMDataManager/eSIMDataManager.slnx -t:Run -f net10.0-android
```

iOS:

```bash
dotnet build eSIMDataManager/eSIMDataManager.slnx -t:Run -f net10.0-ios
```

Mac Catalyst:

```bash
dotnet build eSIMDataManager/eSIMDataManager.slnx -t:Run -f net10.0-maccatalyst
```

Windows:

```bash
dotnet build eSIMDataManager/eSIMDataManager.slnx -t:Run -f net10.0-windows10.0.19041.0
```

## Architecture

1. `EsimStore` acts as the application's central in-memory data source and seeds sample plans, profiles, usage data, and top-up packages during startup.
2. `MainViewModel` coordinates `DashboardViewModel`, `ProfilesViewModel`, `StoreViewModel`, and `TopUpViewModel`.
3. User actions such as purchase, activation, renewal, and top-up are routed through view models and executed against `EsimStore`.
4. `EsimStore` raises a `Changed` event whenever application data is modified.
5. `MainViewModel` propagates updates to the UI, ensuring all data-bound views remain synchronized.
6. `DialogService` manages confirmations and notifications while `NavigationService` handles application navigation.
7. All operations execute locally and do not communicate with carriers, payment processors, databases, or cloud services.

## Project Structure

Paths below are relative to the project directory:

- `Views/` – Application pages including `DashboardPage`, `ProfilesPage`, `StorePage`, and `AppShell`.
- `Controls/` – Reusable popup and overlay content including `QrPopupContent`, `TopUpPopupContent`, `PurchasePopupContent`, and supporting UI components.
- `ViewModels/` – Presentation logic including `MainViewModel`, `DashboardViewModel`, `ProfilesViewModel`, `StoreViewModel`, and `TopUpViewModel`.
- `Models/` – Domain entities including `Plan`, `EsimProfile`, `DailyUsage`, `TopUpPack`, and supporting enumerations.
- `Services/` – Application services including `EsimStore`, `DialogService`, `NavigationService`, and related interfaces.
- `Resources/` – Images, fonts, styles, themes, and application assets.

## Default Behavior

- All plans, activation codes, QR information, usage metrics, pricing details, and eSIM profiles are demonstration data.
- Purchase, activation, renewal, and top-up workflows execute entirely within the application's in-memory store.
- No carrier APIs, payment gateways, storage services, databases, or cloud endpoints are connected.
- Application data is reset when the application closes.
- A `DEMO ONLY` banner is displayed within the Store page to clearly indicate sample behavior.

## Limitations

- All application data exists only in memory and is lost after the application closes.
- eSIM installation, activation, and top-up flows are simulated and do not communicate with real mobile carriers.
- Purchase workflows do not process real payments.
- Generated QR codes represent demonstration activation data only.
- No account management, authentication, cloud synchronization, analytics, or backend services are included.
- The application is intended for UI and workflow demonstration purposes.

## Troubleshooting

- **MAUI workload not found:** Install the required workload using `dotnet workload install maui` and rebuild the project.
- **Package restore failures:** Run `dotnet restore` and verify that all Syncfusion package dependencies restore successfully.
- **Syncfusion controls render incorrectly or display evaluation notices:** Verify that `MauiProgram.CreateMauiApp()` includes `.ConfigureSyncfusionCore()` and rebuild the application.
- **Application data is not retained after restart:** This is expected because all data is stored only in memory for the current session.
- **QR code does not appear:** Ensure Syncfusion Barcode Generator packages are restored correctly and the application starts without initialization errors.

## Licensing

- Syncfusion components require an appropriate license under Syncfusion licensing terms.
- A Syncfusion license key is not required when evaluating the sample.
- Refer to the repository `LICENSE` file for applicable terms, disclaimers, and usage conditions.

## Documentation

- [.NET MAUI Installation Guide](https://learn.microsoft.com/dotnet/maui/get-started/installation)
- [.NET MAUI Documentation](https://learn.microsoft.com/dotnet/maui/)
- [MAUI MVVM Guidance](https://learn.microsoft.com/dotnet/architecture/maui/mvvm)
- [Syncfusion .NET MAUI Radial Gauge](https://help.syncfusion.com/maui/radial-gauge/overview)
- [Syncfusion .NET MAUI Cartesian Charts](https://help.syncfusion.com/maui/cartesian-charts/overview)
- [Syncfusion .NET MAUI Barcode Generator](https://help.syncfusion.com/maui/barcode-generator/getting-started)
