# AI-Powered Contextual Map Visualization with .NET MAUI Maps

![AI-Powered Contextual Map Visualization](AI-PoweredContextualMapVisualization.gif)

## Overview

This sample turns a natural-language search such as "show vegetarian restaurants" into a ranked result list and a Syncfusion `SfMaps` map. The marker colors explain why each place matched. The page has a search box, a status banner, a map with a legend, and a result list.

The sample is a single-screen control integration demo, not a place-search service. It searches 45 fictional places in Chennai. All data is demonstration data.

## AI Capabilities

Azure OpenAI reads the query and returns search instructions as JSON: a category, filters, a sort, and a visualization type. Each value comes from a fixed list.

The model never sees the dataset. It cannot invent places, coordinates, ratings, prices, or distances, and it cannot choose marker colors. C# code filters the local data, calculates distances, ranks the matches, and classifies each marker. The AI output is only as accurate as its reading of the query, so a wrong reading gives a wrong filter.

For an unsupported query the model returns `{"status":"Unsupported","message":"..."}`. The app shows the message and leaves the current results unchanged.

## Key Features

- Search by plain-language query.
- Rank results by rating, distance, or price.
- Color markers by food type, distance, rating, or price.
- Show a legend and a class code on each marker, so color is never the only cue.
- Keep the map and the result list in agreement, because both come from the same match list.
- Select a marker to highlight its result, and fit the map to the matches.
- Show neutral gray markers for all 45 places before the first search.

### Ranking rules

The AI picks the sort fields. C# decides the direction of a secondary sort: rating descending, distance ascending, price ascending.

| Search | Filter | Ranking |
|--------|--------|---------|
| Best or highly rated restaurants | Restaurant | Rating descending, then distance ascending |
| Vegetarian or non-vegetarian restaurants | Restaurant with that food type | Rating descending |
| Nearest or nearby petrol stations | Petrol station | Distance ascending (all stations, not only one) |
| Top-rated hotels | Hotel | Rating descending |
| Hotels above 4 stars | Hotel with rating greater than 4 | Rating descending |
| Affordable restaurants | Restaurant with price up to 300 INR | Price ascending, then rating descending |
| Expensive restaurants | Restaurant with price above 600 INR | Price descending |

### Marker colors

| Visualization | Classes |
|---------------|---------|
| FoodType | Vegetarian green, Non-Vegetarian orange |
| Distance | Near (up to 2 km) green, Moderate (up to 5 km) yellow, Far red |
| Rating | Excellent (4.5 and above) green, Good (3.5 up to 4.5) yellow, Average red |
| Price | Affordable (up to 300 INR) green, Moderate (301 to 600 INR) yellow, Expensive red |

Each marker shows a category symbol and a small badge with a class code, for example E for Excellent. The same code and class name appear on the result card and in the legend. The thresholds live in `MapThresholds`. The price bands are sample values, not market definitions.

## AI Workflow

```text
Search query
        ↓
Azure OpenAI intent extraction
        ↓
JSON search instructions
        ↓
SearchIntentValidator
        ↓
LocationSearchService filters, calculates distance, ranks
        ↓
MarkerVisualizationService classifies markers and builds legend
        ↓
SfMaps markers and result list
```

1. `MainViewModel` sends the query to `AzureOpenAIIntentService`.
2. The service asks the model for JSON and passes the reply to `SearchIntentValidator`. The validator rejects unknown properties, unknown values, out-of-range numbers, and category combinations that make no sense, such as a vegetarian hotel. A rejected reply shows an error. There is no keyword fallback.
3. `LocationSearchService` filters the dataset with LINQ, calculates Haversine distances from the reference point (13.0827, 80.2707), and ranks the matches. Ties are broken by location ID.
4. `MarkerVisualizationService` classifies each match for the chosen visualization and builds the legend.
5. The view model builds the result list and the map markers from the same match list.

## AI Models and Services

`AzureOpenAIIntentService` sends a chat-completion request with JSON-object response formatting and a system prompt that defines the allowed values. JSON-object mode works with every chat deployment. The sample does not use the strict JSON-schema format, because the supported and unsupported replies have different shapes. `SearchIntentValidator` checks the reply in C#.

The model is selected by the configured Azure deployment, for example `gpt-4o`. No model decides ranking, distance, or color.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfMaps` with `MapTileLayer` | Draws the map background and the result markers. |

The search box, status banner, legend, and result list use standard .NET MAUI controls.

The tile layer uses OpenStreetMap raster tiles (`https://tile.openstreetmap.org/{z}/{x}/{y}.png`). A shape layer only draws region outlines, so it cannot show Chennai streets. Only the map background uses the tile server. The search never calls it. Marker drawing uses `MarkerTemplate` with a `MapMarker` subclass, `MapMarkerModel`, that carries the color, symbol, and selection state. Selecting a marker runs `MarkerSelectedCommand`, and the map fits the matches with `MapTileLayer.LatLngBounds`.

## Getting Started

### Prerequisites and Platforms

- .NET 11 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `Syncfusion.Maui.Maps`, and `Syncfusion.Maui.Core`.
- An authorized Syncfusion license where required for your use. Set the `SYNCFUSION_LICENSE_KEY` environment variable if you see a trial banner.
- Internet access on the device, to load map tiles.

The project targets `net11.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net11.0-windows10.0.19041.0` on Windows. iOS and Mac Catalyst require a supported macOS toolchain.

### Configure Azure OpenAI

Set these environment variables before you launch the app:

| Setting | Environment variable |
|---------|----------------------|
| Endpoint, for example `https://my-resource.openai.azure.com/` | `AZURE_OPENAI_ENDPOINT` |
| Deployment name | `AZURE_OPENAI_DEPLOYMENT_NAME` |
| API key | `AZURE_OPENAI_API_KEY` |

If a value is missing or invalid, the header shows "AI Not Configured" and the status banner explains what to fix. To remove the trial banner, set `SYNCFUSION_LICENSE_KEY` the same way.

Do not commit credentials or embed a production key in the app. A key stored in a mobile or desktop app can be extracted by anyone who has the app. A deployed app should call Azure OpenAI through a backend you control, or use short-lived tokens issued by one.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Map/AIMapVisualization/AIMapVisualization/AIMapVisualization.csproj"
dotnet build "AI Solutions/Map/AIMapVisualization/AIMapVisualization/AIMapVisualization.csproj" -f net11.0-android
```

Choose another supported target on its required build host. After launching the app from Visual Studio or VS Code, enter a query such as "show vegetarian restaurants" and inspect the markers, legend, and result list.

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `AIMapVisualization/Models/` | Data and search models, thresholds, result and marker models. |
| `AIMapVisualization/ViewModels/MainViewModel.cs` | Search flow, selection, and UI state. |
| `AIMapVisualization/Views/MainPage.xaml` | The single page: search, map, legend, and results. |
| `AIMapVisualization/Services/AzureOpenAIIntentService.cs` | Azure OpenAI call, prompt, timeouts, and error mapping. |
| `AIMapVisualization/Services/SearchIntentValidator.cs` | Strict validation of the AI reply. |
| `AIMapVisualization/Services/LocationDataService.cs` | Loads `Resources/Raw/locations.json`. |
| `AIMapVisualization/Services/LocationSearchService.cs` | Filtering, Haversine distance, and ranking. |
| `AIMapVisualization/Services/MarkerVisualizationService.cs` | Marker classes, colors, and legends. |

If a search fails, check the service configuration and the status banner. If the map background is blank, check the device's internet access. On windows 900 device-independent units wide or more, the search and results sit in a left column and the map fills the right side. On narrower screens they stack vertically.

See [Syncfusion Maps](https://help.syncfusion.com/maui/maps/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements), [Azure AI documentation](https://learn.microsoft.com/azure/foundry/), and [.NET MAUI documentation](https://learn.microsoft.com/dotnet/maui/).

## Responsible AI Considerations

Search queries are sent to Azure OpenAI. Do not enter confidential or personal data unless it is approved for that service. The model only chooses from fixed options, and C# validates its reply, but it can still misread a query. Check that the filters and ranking match what you asked for.

## Limitations

- The data is 45 fictional places, not live data.
- "Nearby" and distances are measured from a fixed reference point in central Chennai (13.0827, 80.2707), not from the device location.
- Credentials come from environment variables on the device. There is no credential broker.
- A reply that fails validation shows an error. There is no keyword fallback.
- The public OpenStreetMap tile server is meant for light use. For a shipped app, switch `UrlTemplate` in `Views/MainPage.xaml` to a commercial tile provider and follow its terms. The page shows the required attribution "OpenStreetMap contributors".
- The price bands are sample values.
- The sample has no persisted search history and no unit tests.
