# Travel Planner

![Travel Planner demo](TravelPlannerDemo.gif)

## Overview

Travel Planner is a .NET MAUI sample for planning trips through a guided conversation. It collects a destination, dates, trip type, and interests, then displays a summary, attractions, hotels, and food spots.

It combines Syncfusion chat, maps, and clearly labeled fallback data.

## AI Capabilities

### Personalized Itinerary Recommendations

The app sends one Azure OpenAI request with destination, dates, trip type, and interests. It asks for strict JSON: a summary and lists of five places, five hotels, and five food spots. Each card requests a name, address, and rating; places also request coordinates. The app, not the model, asks the trip questions.

### Response Parsing and Map Data

The parser removes Markdown fences and accepts common field names and coordinate formats. Missing names, addresses, or ratings receive defaults. Cards use bundled `image_not_available.png` placeholders. Top-place coordinates become map markers; missing coordinates are geocoded, and unlocated places are omitted.

### Sample Itinerary Fallback

If credentials are missing, a request fails, or a category is empty, the app shows a built-in itinerary with five attractions, four hotels, and five food spots. A chat notice states that sample details are not AI-generated or verified for the destination.

## Key Features

### Guided Trip Conversation

The assistant collects a destination, date range, trip type (Couple, Solo, Friends, or Family), and interests. At least one interest is required. After generation, the conversation is locked; Restart clears it for another plan.

### Date and Interest Selection

The `SfCalendar` range dialog disables past dates, requires a future start date, and requires the end date to follow the start. The interest dialog offers 13 chips, including food, culture, nature, beaches, and photography.

### Maps and Trip Summary

OpenStreetMap tiles show the destination and available attraction markers. The summary drawer contains a map, summary, and lists of places, hotels, and food spots. Cards show a name, address, placeholder image, and read-only rating. Selecting a place can focus its marker.

### Adaptive Layout

On phones, a floating action opens the assistant in a bottom sheet over the map. On desktop, the map and assistant are side by side. The summary drawer slides over the assistant panel. Loading animation and overlay appear during generation.

## AI Workflow

```text
Destination, Dates, Trip Type, and Interests
                    ↓
       TravelPlannerViewModel
                    ↓
          OpenAIServices
                    ↓
       Azure OpenAI Chat Completion
                    ↓
   Parsed Summary, Places, Hotels, Food
                    ↓
       Cards and OpenStreetMap Pins
```

## AI Models and Services

### Model and Provider

The implemented live provider is Azure OpenAI chat completions. `OpenAIServices` reads the endpoint, key, deployment name, and API version from environment variables. The default deployment name is `gpt-4o-mini`, and the default API version is `2024-08-01-preview`. Provider switching and local models are not implemented.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MainPage` | Map, chat, dialogs, and summary. |
| `TravelPlannerViewModel` | Guided flow and trip state. |
| `OpenAIServices` | Azure requests and response parsing. |
| `TripInput`, `TripRecommendation` | Request and itinerary data. |
| `PlaceCard`, `MapMarkerLabel` | Card and map marker data. |
| `DotAnimationBehavior` | Animated loading indicator. |

Itineraries remain in memory and are not saved or synchronized.

## Syncfusion Controls Used

- `SfAIAssistView` — guided conversation and suggestions.
- `SfBottomSheet` — phone assistant panel.
- `SfChip` and `SfChipGroup` — trip types and interests.
- `SfCalendar` — date range.
- `SfListView` — place, hotel, and food cards.
- `SfRating` — read-only ratings.
- `SfMaps` and `MapTileLayer` — OpenStreetMap tiles and trip markers.

## Getting Started

### Prerequisites

- .NET 10 SDK and the MAUI workload for your target platform.
- NuGet access to packages in `TravelPlanner.csproj`.
- Internet access for Azure OpenAI, map tiles, and geocoding.
- Azure OpenAI credentials for live itineraries; otherwise sample data is used.

### Supported Platforms

- Android: `net10.0-android` (Android workload).
- iOS: `net10.0-ios` (macOS and Apple toolchain).
- Mac Catalyst: `net10.0-maccatalyst` (macOS and Apple toolchain).
- Windows: `net10.0-windows10.0.19041.0` (Windows).

### Configure AI and Licensing

Set these variables in the environment used to launch the app:

- `AZURE_OPENAI_ENDPOINT`: Azure OpenAI endpoint.
- `AZURE_OPENAI_KEY`: Azure OpenAI key.
- `AZURE_OPENAI_CHAT_DEPLOYMENT`: Optional deployment; defaults to `gpt-4o-mini`.
- `AZURE_OPENAI_API_VERSION`: Optional version; defaults to `2024-08-01-preview`.
- `SYNCFUSION_LICENSE_KEY`: License key read at startup.

Endpoint and key are required for live recommendations. Do not commit credentials. Missing settings select labeled sample data. Syncfusion licensing is registered in `App.xaml.cs`; provide a valid key for licensed use.

### Restore, Build, and Run

From `Use Case Samples/Travel Planner`, restore and run Android:

```text
dotnet restore TravelPlanner.slnx
dotnet build TravelPlanner/TravelPlanner.csproj -t:Run -f net10.0-android
```

For Windows, use `net10.0-windows10.0.19041.0`. On macOS, use `net10.0-ios` or `net10.0-maccatalyst`. You can also launch from Visual Studio or VS Code.

Enter a destination, choose future dates, select a trip type and interest, then open the summary drawer. Restart clears the trip.

### Project Structure

- `TravelPlanner/`: Main page, startup, and shared UI.
- `TravelPlanner/ViewModels/`: Guided planning state and commands.
- `TravelPlanner/Models/`: Trip, card, and map marker data.
- `TravelPlanner/Services/`: Azure requests and parsing.
- `TravelPlanner/Resources/`: Images, fonts, and styles.
- `TravelPlanner/Platforms/`: Platform startup and keyboard support.

### Troubleshooting and Documentation

- **Sample itinerary appears:** Check endpoint and key before launch; failed or incomplete results also trigger fallback.
- **Azure request fails:** Verify endpoint, key, deployment, API version, and network.
- **No marker appears:** Coordinates may be missing and address geocoding may fail.
- **Map is blank:** Check access to OpenStreetMap tiles.
- **Build target unavailable:** iOS and Mac Catalyst require macOS; Windows requires Windows.

Documentation: [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion Maps](https://help.syncfusion.com/maui/maps/getting-started), [Syncfusion .NET MAUI Controls](https://help.syncfusion.com/maui/introduction/overview), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Destination, date, trip type, and interests are sent to Azure OpenAI in live mode. Avoid entering sensitive travel details. The model can produce inaccurate locations, ratings, addresses, and summaries; confirm important information through current official sources.

The app does not book travel, check real-time prices, or confirm availability. It is not a source of official visa, safety, health, or transportation guidance. Sample recommendations are explicitly labeled, but users should still check the source label before relying on itinerary data.

## Limitations

- Recommendations depend on Azure OpenAI availability and response quality.
- The generated itinerary is a single response, not an interactive live trip schedule.
- Real-time booking, opening hours, prices, and availability are not checked.
- The model does not return images; cards use a bundled placeholder image.
- Places without coordinates may be omitted from the map if geocoding fails.
- Map tiles and address geocoding need network access.
- The fallback itinerary is demonstration data and is not verified for the selected destination.
- Trip plans are not saved or synchronized between app launches.
