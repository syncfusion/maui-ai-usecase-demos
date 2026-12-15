# AI-Powered Contextual Map Visualization

A .NET MAUI sample that turns a natural-language search such as "show vegetarian restaurants" into a ranked list and a map whose marker colors explain the result. It runs on Android, iOS, Windows and Mac Catalyst.

The sample uses 45 fictional places in Chennai. All data is demonstration data.

## How it works

Three parts each do one job:

| Part | Job |
|------|-----|
| Azure OpenAI | Reads the query and returns search instructions as JSON. |
| C# services | Validate the instructions, filter and rank the local data, calculate distances, classify each marker. |
| Syncfusion SfMaps | Draws the map and the markers. |

The AI never sees the dataset. It cannot invent places, coordinates, ratings, prices or distances, and it cannot choose marker colors. It only names a category, filters, a sort and a visualization type from a fixed list.

The flow for one search:

1. `MainViewModel` sends the query to `AzureOpenAIIntentService`.
2. The service asks the model for JSON and passes the reply to `SearchIntentValidator`. The validator rejects unknown properties, unknown values, out-of-range numbers and category combinations that make no sense (for example a vegetarian hotel). A rejected reply shows an error. There is no keyword fallback.
3. For an unsupported query the model returns `{"status":"Unsupported","message":"..."}`. The app shows the message and leaves the current results unchanged.
4. `LocationSearchService` filters the dataset with LINQ, calculates Haversine distances from the reference point (13.0827, 80.2707) and ranks the matches. Ties are broken by location ID.
5. `MarkerVisualizationService` classifies each match for the chosen visualization and builds the legend.
6. The view model builds the results list and the map markers from the same match list, so both always agree.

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

Color is never the only cue. Each marker shows a category symbol and a small badge with a class code (for example E for Excellent, or the rupee sign repeated for price). The same code and class name appear on the result card and in the legend. The thresholds live in `MapThresholds`. The price bands are sample values, not market definitions.

Before the first search, all 45 places appear with neutral gray markers.

## Map layer

The map uses `MapTileLayer` with OpenStreetMap raster tiles (`https://tile.openstreetmap.org/{z}/{x}/{y}.png`). A shape layer only draws region outlines, so it cannot show Chennai streets. The tiles are used for the background only. The search never goes to the tile server.

- No API key is needed.
- The device needs internet access to load tiles.
- The page shows the required attribution "OpenStreetMap contributors".
- The public OpenStreetMap tile server is meant for light use. For a shipped app, switch `UrlTemplate` in `Views/MainPage.xaml` to a commercial tile provider and follow its terms.

Selecting a marker uses `MarkerSelectedCommand`. The map fits the matching places using `MapTileLayer.LatLngBounds`. The marker drawing uses `MarkerTemplate` with a `MapMarker` subclass (`MapMarkerModel`) that carries the color, symbol and selection state.

## Configure Azure OpenAI

You need an Azure OpenAI resource with a chat model deployment, such as `gpt-4o`. Set these values outside source control. Environment variables take priority over the settings file.

| Setting | Environment variable | Settings file key |
|---------|----------------------|-------------------|
| Endpoint | `AZURE_OPENAI_ENDPOINT` | `Endpoint` |
| Deployment name | `AZURE_OPENAI_DEPLOYMENT` | `DeploymentName` |
| API key | `AZURE_OPENAI_KEY` | `ApiKey` |
| API version (optional) | `AZURE_OPENAI_API_VERSION` | `ApiVersion` |
| Timeout in seconds (optional, default 30) | `AZURE_OPENAI_TIMEOUT_SECONDS` | `TimeoutSeconds` |

Environment variables work for Windows and Mac Catalyst launched from a shell. Mobile devices do not see your shell variables, so use the settings file there:

1. Copy `AIMapVisualization/Resources/Raw/appsettings.local.sample.json` to `AIMapVisualization/Resources/Raw/appsettings.local.json`.
2. Fill in your values.
3. Rebuild. The file is packaged with the app. It is listed in `.gitignore`, so it is not committed.

If a value is missing or invalid, the header shows "AI Not Configured" and the status banner explains what to fix.

The service uses JSON-object output mode, which every chat deployment supports, and validates the reply in C#. The sample does not use the strict JSON-schema response format because the supported and unsupported replies have different shapes.

### Production note

A key stored in a mobile or desktop app can be extracted by anyone who has the app. For production, call Azure OpenAI from a backend you control, or use short-lived tokens issued by one. This sample has no backend on purpose.

## Run the app

Open `AIMapVisualization.slnx` in Visual Studio or run the project from the command line, for example `dotnet build -f net10.0-android` from the `AIMapVisualization` folder. Register a Syncfusion license key in `MauiProgram.cs` if you see a trial banner.

## Run the tests

The deterministic logic (dataset, filtering, ranking, distances, marker classes, response validation) has no MAUI dependency and is covered by unit tests:

```
dotnet test AIMapVisualization.Tests
```

The tests do not call Azure OpenAI.

## Project layout

| Path | Purpose |
|------|---------|
| `Models/` | Data and search models, thresholds, result and marker models |
| `ViewModels/MainViewModel.cs` | Search flow, selection, UI state |
| `Views/MainPage.xaml` | The single page: search, map, legend, results |
| `Services/AzureOpenAIIntentService.cs` | Azure OpenAI call, prompt, timeouts, error mapping |
| `Services/SearchIntentValidator.cs` | Strict validation of the AI reply |
| `Services/LocationDataService.cs` | Loads `Resources/Raw/locations.json` |
| `Services/LocationSearchService.cs` | Filtering, Haversine distance, ranking |
| `Services/MarkerVisualizationService.cs` | Marker classes, colors, legends |
| `AIMapVisualization.Tests/` | Unit tests |

## Layout

On windows 900 device-independent units wide or more, the search and results sit in a left column and the map fills the right side. On narrower screens the search, map and results stack vertically.
