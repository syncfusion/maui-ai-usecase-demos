# Travel Planner

![Travel Planner demo](TravelPlannerDemo.gif)

## Overview

Travel Planner is a .NET MAUI sample that plans a complete, day-by-day trip through a guided conversation. The user gives a destination, dates, traveller type, interests, budget and preferred pace. Azure OpenAI generates an itinerary that covers every travel date, and the result opens in a Right Drawer over the Trip Assistant chat.

The chat with `SfAIAssistView` is the hero of the screen. The drawer shows the result of that conversation.

## Features

- **Guided trip conversation:** destination, dates, traveller type (Solo, Couple or Friends), interests, budget and preferred pace, one question at a time.
- **Complete itinerary:** one entry for every date from start to end, with no empty days. Each day has a theme, the places in visiting order, and morning, afternoon and evening blocks.
- **Personalised plans:** the answers change the AI request, so different preferences give different plans. Relaxed days have fewer stops than Packed days.
- **Time-based scheduling:** each block shows a start time, duration, attractions, a sunset point in the evening and a tip.
- **Attraction and restaurant details:** category, visit duration, best time, entry fee (or "Free or not available"), highlights, and breakfast, lunch and dinner options with cuisine, cost range, popular dishes and distance.
- **Travel guidance:** a chip between stops shows distance, travel time and transport mode, or "Not estimated" when the AI gives no value.
- **Experiences and trip summary:** destination-specific experiences, plus total duration, attraction count, estimated sightseeing time, budget insights and travel tips.
- **Right Drawer:** slides over the chat, opens when the plan is ready, and can be reopened from the "View itinerary" suggestion. It is the same width as the Trip Assistant: 600 px on desktop, and the full width on phones.
- **Sample fallback:** without credentials, or when the AI request fails or stays invalid, a sample itinerary covers every selected date. A banner says why it is shown.

## AI Workflow

```text
Destination, dates, traveller type, interests, budget, and pace
                          ↓
                TravelPlannerViewModel
                          ↓
       OpenAIServices.GetItineraryAsync (one request, one retry)
                          ↓
          Parse JSON into ItineraryPlan
                          ↓
  ItineraryValidator: every date, morning/afternoon/evening stops
                          ↓
        Valid plan ─────────── or ──── SampleItineraryFactory
                          ↓                       (with banner)
            Right Drawer over the chat
```

The prompt asks the model to:

- return one day for every date in the range, in order, with no empty day;
- give each day attractions in the morning, afternoon and evening, and at least two stops;
- group nearby stops, avoid crowded days and balance sightseeing with rest;
- prioritise the chosen interests and budget;
- use `null` for anything it does not know, and never invent a rating.

Traveller types are described in the prompt: Solo is one person, Couple is two people, and Friends is three or more people.

## AI Models and Services

### Model and Provider

The live provider is Azure OpenAI chat completions, called through the `Azure.AI.OpenAI` SDK (`AzureOpenAIClient` and `ChatClient`). `OpenAIServices` reads the endpoint, key and deployment from environment variables. The default deployment is `gpt-4o-mini`. The response is requested as a JSON object. OpenAI and other providers are not implemented.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `MainPage` | Map, chat, dialogs, and the `SfNavigationDrawer` that hosts the itinerary. |
| `ItineraryDrawerView` | Drawer content: header, day tabs, day banner, timeline, restaurants, experiences and summary. |
| `TravelPlannerViewModel` | Guided flow, trip state and the itinerary build with its fallback. |
| `OpenAIServices` | Azure requests, the prompt, and JSON parsing into the models. |
| `ItineraryValidator` | Checks that the plan covers every date and every part of each day. |
| `SampleItineraryFactory` | Builds the labelled sample itinerary. |
| `Models/Itinerary.cs` | Plan, day, block, attraction, restaurant, transit, experience and summary data. |

The itinerary is kept in memory for the current session. Restart clears it, and nothing is saved between launches.

## Syncfusion Controls Used

- `SfAIAssistView`: the guided conversation and suggestions (hero control).
- `SfNavigationDrawer`: the Right Drawer over the chat.
- `SfListView`: the horizontal day tabs.
- `SfChip` and `SfChipGroup`: traveller types, interests and transit chips.
- `SfBottomSheet`: the phone chat panel.
- `SfCalendar`: the trip date range.
- `SfMaps` and `MapTileLayer`: the destination map.

The loading indicator is the native `ActivityIndicator` in the busy overlay.

## Screenshots

The demo above shows the earlier version of the sample. A screenshot of the Right Drawer will be added once it has been captured on a device.

## Requirements

- .NET 10 SDK, with the .NET MAUI workload for the target platform.
- Android SDK and JDK 17 for Android builds. Mac for iOS and Mac Catalyst. Windows for the Windows target.
- NuGet access for the packages in `TravelPlanner.csproj`, including `Syncfusion.Maui.NavigationDrawer`.
- A Syncfusion license key for licensed use.
- Azure OpenAI access for live itineraries (optional; sample data is used without it).
- Internet access for map tiles and address lookups.

## Getting Started

### Configure Azure OpenAI and Syncfusion

Set these environment variables in the environment that launches the app:

- `AZURE_OPENAI_ENDPOINT`: the Azure OpenAI endpoint.
- `AZURE_OPENAI_KEY`: the Azure OpenAI key.
- `AZURE_OPENAI_CHAT_DEPLOYMENT`: optional; defaults to `gpt-4o-mini`.
- `SYNCFUSION_LICENSE_KEY`: the Syncfusion license key, read at startup.

Do not commit credentials. Without the endpoint and key, the sample itinerary is shown with a banner.

### Restore, Build and Run

From `Use Case Samples/Travel Planner`:

```text
dotnet restore TravelPlanner.slnx
dotnet build TravelPlanner/TravelPlanner.csproj -t:Run -f net10.0-android
```

For Windows, use `net10.0-windows10.0.19041.0`. On macOS, use `net10.0-ios` or `net10.0-maccatalyst`. You can also run the app from Visual Studio.

### Try It

1. Tap **Build trip with AI** on a phone, or use the chat on desktop.
2. Enter a destination, choose future dates, pick a traveller type and select interests, then tap **Done**.
3. Choose a budget and a preferred pace.
4. The Right Drawer opens with the itinerary. Use the day tabs to move between days, and close the drawer to return to the chat.
5. Tap **View itinerary** in the chat to reopen the drawer. Restart clears the trip.

### Project Structure

- `TravelPlanner/`: main page, startup and the drawer view.
- `TravelPlanner/ViewModels/`: the guided flow and trip state.
- `TravelPlanner/Models/`: trip input, itinerary and map marker data.
- `TravelPlanner/Services/`: Azure requests, validation and the sample factory.
- `TravelPlanner/Resources/`: images, fonts and styles.
- `TravelPlanner/Platforms/`: platform startup and keyboard support.

### Troubleshooting

- **Sample itinerary appears:** check the endpoint and key. The banner says whether the service could not be reached or the result was incomplete.
- **Day count is wrong:** the model may have returned fewer or more days. The app retries once, then shows the sample.
- **Map is blank:** check access to OpenStreetMap tiles.
- **Build target unavailable:** iOS and Mac Catalyst need macOS; Windows needs Windows.

Documentation: [Syncfusion .NET MAUI Controls](https://help.syncfusion.com/maui/introduction/overview), [Syncfusion AIAssistView](https://help.syncfusion.com/maui/aiassistview/getting-started), [Syncfusion Maps](https://help.syncfusion.com/maui/maps/getting-started), [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), and [.NET MAUI](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Destination, dates, traveller type, interests, budget and pace are sent to Azure OpenAI in live mode. Avoid entering sensitive travel details. The model can produce inaccurate places, distances, travel times, prices and opening information. The drawer labels these as estimates; confirm important details through current official sources.

The app does not book travel, check live prices or confirm availability. It is not a source of official visa, safety, health or transport guidance. Sample data is labelled, but check the banner before relying on any itinerary.

## Limitations

- Itineraries depend on Azure OpenAI availability and response quality.
- Times, distances, fees and prices are estimates from the model, not live data.
- Traffic is described in text only; there is no live traffic data.
- The model does not return photos; the drawer uses bundled category pictures (matched by the attraction's category or name, or picked at random when nothing matches). They are generic, not photos of the places.
- Itineraries are kept in memory and are not saved between launches.
- Map tiles and address lookups need network access.
