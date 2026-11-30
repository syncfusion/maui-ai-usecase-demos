# WardrobeAI

![WardrobeAI demo](WardrobeDemo.gif)

## Overview

WardrobeAI is a .NET MAUI wardrobe and outfit-planning sample. It manages clothing, outfit plans, weather-aware suggestions, and missing essentials using a local EF Core SQLite database.

Azure OpenAI can recommend outfits and shopping picks. Local deterministic logic keeps planning available when live AI is not configured or returns unusable data.

## AI Capabilities

### Daily Outfit Suggestions

The dashboard sends occasion, weather, gender, age group, style, budget, and closet item metadata. The model must select only closet IDs and may leave an outfit slot empty rather than inventing clothing. Photos, user name, email, and location are not sent.

The match score is calculated locally: 25% color harmony, 25% style, 30% occasion, and 20% weather. It is not a model score.

### Outfit Planner

The planner requests a main look and up to two alternatives for Work, Meeting, Casual, and Party. It caches the initial four-occasion response; selecting an occasion later requests a new plan. The app calculates Match, Style, Comfort, and Trend gauges.

If AI is unavailable or the response is invalid, local logic scores combinations of up to 20 tops, bottoms, dresses, and footwear items, then keeps the best three. If required closet items are missing, the app asks the user to add them.

### Smart Shopping

The Shop tab sends closet, preferences, budget, and a 21-item essentials catalog. It asks for up to 12 catalog items, then validates names, removes duplicates and owned items, and displays up to six.

If the response is unusable, local ranking considers owned-piece pairings and missing categories. Picks are refreshed when the closet or monthly budget changes.

## Key Features

### Dashboard and Closet

The dashboard shows weather, today's outfit, upcoming plans, and quick actions. Closet cards display clothing details and photos; search and category chips filter them. Users can add a garment from the gallery or camera and enter category, occasion, style, color, material, season, and pattern.

### Planner and Shopping

Users plan an occasion for a date, review the generated look and alternatives, and save plans for the dashboard. Shopping shows closet coverage, budget guidance, missing essentials, estimated prices, and stored Amazon search links. Prices are estimates, not live store prices.

### Profile and Layout

Profile settings include style preferences, monthly budget, and avatar. Phones and tablets use tabs; desktop uses a side rail and split views. Closet photos are stored locally as base64 data.

### Local Data

EF Core SQLite stores the seeded user, clothing, plans, and related data at `FileSystem.AppDataDirectory/wardrobe.db`. Preferences store the monthly budget and style settings.

## AI Workflow

```text
Closet, Weather, Occasion, and Preferences
                    ↓
         Outfit or Shopping Service
                    ↓
       Azure OpenAI Structured Response
                    ↓
         Validate IDs and Catalog Items
                    ↓
       Display or Use Local Fallback
```

## AI Models and Services

### Provider and Validation

`Azure.AI.OpenAI` provides outfit and shopping completions. Prompt builders assemble closet and preference context, and response contracts define the structured data. Outfit IDs must match closet items; shopping picks must match the essentials catalog.

`OutfitScorer` calculates outfit scores locally. Local outfit combinations and catalog ranking are fallback behavior, not AI-generated recommendations.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `AI/` | Azure services, contracts, prompt builders, and scoring. |
| `Data/` and `Repositories/` | EF Core SQLite and wardrobe data access. |
| `Services/` | Weather, location, budget, navigation, and analysis. |
| `ViewModels/` and `Views/` | Dashboard, closet, planner, shop, and profile UI. |
| `MauiProgram.cs` | App and service registration. |

## Syncfusion Controls Used

- `SfTabView` — phone and tablet navigation.
- `SfChipGroup` and `SfChip` — filters and preferences.
- `SfRotator` — outfit cards.
- `SfRadialGauge` — outfit scores.
- `SfComboBox` and `SfDatePicker` — closet and plan forms.
- `SfPopup`, `SfAccordion`, `SfAvatarView`, and `SfButton` — profile, details, and actions.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion packages referenced by `WardrobeAI.csproj`.
- EF Core SQLite and CommunityToolkit.Mvvm packages.
- Azure OpenAI configuration for live recommendations.
- Location permission and network access for weather.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI and Licensing

Set environment variables before launch:

| Variable | Purpose |
| --- | --- |
| `AZURE_API_BASE` | Azure endpoint (absolute HTTP or HTTPS URL). |
| `AZURE_API_KEY` | Azure OpenAI API key. |
| `SYNCFUSION_LICENSE_KEY` | Optional license registration. |

The deployment defaults to `gpt-4.1-mini`. Live AI requires both endpoint and key. The API version placeholder in source is not read by the services; the SDK uses its defaults. Weather uses Open-Meteo and device location without a weather API key. Do not commit credentials.

### Restore, Build, and Run

From `Use Case Samples/WardrobeAI`:

```text
dotnet restore WardrobeAI/WardrobeAI.csproj
dotnet build WardrobeAI/WardrobeAI.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows. iOS and Mac Catalyst require macOS. Add closet items, then open the Planner or Shop tab to explore recommendations.

### Project Structure

`WardrobeAI/` contains `AI/`, `Data/`, `Repositories/`, `Models/`, `Services/`, `ViewModels/`, `Views/`, `Resources/`, and platform files.

### Troubleshooting and Documentation

- **Fallback recommendations:** Check endpoint, key, and deployment configuration.
- **Weather unavailable:** Check network access and location permission.
- **Database issue:** Confirm app access to `FileSystem.AppDataDirectory`.
- **License watermark:** Set `SYNCFUSION_LICENSE_KEY`.

Documentation: [Syncfusion MAUI Controls](https://help.syncfusion.com/maui/introduction/overview), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Outfit prompts contain closet metadata and style preferences. Do not include unnecessary personal information. Recommendations are suggestions, not guarantees of fit, comfort, or suitability.

Shopping picks, pairing reasons, links, and prices may be inaccurate. Review items and retailer details before spending. The app does not provide live inventory.

## Limitations

- Live AI requires an Azure endpoint and key.
- Weather depends on location permission and network access.
- Fallback recommendations are local logic, not AI.
- Shopping prices are estimates and links are search links.
- Clothing images and wardrobe data are stored on-device.
- The SQLite database is not cloud-synchronized.
- Store availability is not checked.
