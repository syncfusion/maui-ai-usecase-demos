# AI Geographic Service Availability with .NET MAUI Maps

![AI-powered geographic service availability in Syncfusion Maps](AI-PoweredGeographicServiceAvailabilityVisualization.gif)

## Overview

This sample turns a natural-language question such as "Which regions have poor healthcare availability?" into a Syncfusion `SfMaps` shape-layer map. Eight regions of Chennai are colored green, yellow or red by service availability. Selecting a region shows its metrics and an AI-written insight.

This is a focused control integration sample, not a planning tool. All data is demonstration data: 60 fictional facilities, synthetic populations and simplified service zones that are not official administrative boundaries. The app does not save searches or results.

## AI Capabilities

One service, `AIAvailabilityService`, makes two Azure OpenAI calls:

1. **Query interpretation.** The model returns the service category, an optional facility subtype and the analysis intent (`GeneralAvailability` or `LowAvailability`). Unsupported categories, invalid subtypes and multi-category questions are rejected with a message.
2. **Regional classification.** C# sends the model the metrics it calculated for all eight regions. The model classifies each region as High, Moderate or Low and writes a short insight that cites those metrics.

The model never sees the facility list and never calculates a number. C# validates each response before it reaches the map. An invalid response is rejected and the existing map stays unchanged.

## Key Features

- Four service categories analyzed with one rubric: Healthcare, Sports, Education and Public Transport.
- Subtype filtering. "Which areas have fewer hospitals?" analyzes hospitals only.
- One `MapShapeLayer`, loaded once from local GeoJSON and reused for every search. Only the data items, and with them the shape fill colors, change.
- Neutral gray regions before the first search, and a legend titled for the active category, for example "Education Availability".
- A shared selected region ID for the map, the region cards and the metrics panel. The selected shape keeps its availability fill and gets an indigo border.
- Zoom and pan by gesture or mouse wheel, plus zoom buttons.
- A two-column layout (35% panel, 65% map) on wide windows, and a map-focused layout with a collapsible insights panel on phones.
- Cancellation of an outdated request when a new search starts.
- Status messages for configuration errors, timeouts and invalid AI responses, with a Retry option.

## AI Workflow

```text
Search query
      ↓
AIAvailabilityService: interpret query → category, subtype, intent (validated)
      ↓
AvailabilityAnalysisService: filter facilities, density, distance, baseline
      ↓
AIAvailabilityService: classify regions and write insights (validated against the baseline)
      ↓
MapVisualizationService: colors and legend
      ↓
SfMaps shape layer and insight cards
```

### Metrics and baseline

`AvailabilityAnalysisService` calculates these values for each region:

| Metric | Calculation |
| --- | --- |
| Matching facilities | Count of matching facilities inside the region. |
| Facilities per 10,000 residents | `FacilityCount / Population × 10000` |
| Nearest facility | Haversine distance from the region's reference point to the nearest matching facility, which may be in another region. |

The baseline score is `0.6 × density + 0.4 × (1 − distance)`. Both values are min-max scaled across the eight regions. A score of 0.70 or more is High, 0.40 or more is Moderate, and anything lower is Low. The same rubric applies to every category.

If no matching facility exists anywhere, the app shows a no-data message and keeps the map gray. It never invents a distance or a class.

### Response validation

`AIResponseValidator` accepts a classification only when it has:

- exactly eight known region IDs, with no duplicates,
- only the values `High`, `Moderate` and `Low`,
- a non-empty insight for each region,
- no class more than one step from the C# baseline. A region with no facilities can never be High.

## AI Models and Services

`AIAvailabilityService` uses `AzureOpenAIClient` and the Azure AI OpenAI chat-completions API with a JSON-object response format. Each request times out after 40 seconds. The prompts treat the user's text as data and tell the model to ignore instructions inside it. The code sets no temperature, because some deployments reject it. The deployment name decides which model runs.

`AzureBaseService` reads the endpoint, deployment name and key from environment variables. No local AI fallback is registered.

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfMaps` with `MapShapeLayer` | Draws GeoJSON region shapes, binds fill colors through `ShapeColorValuePath`, and handles selection and data labels. |
| `MapZoomPanBehavior` | Provides zoom and pan. |

The map uses no tile server, so it needs no network access. The list, cards and legend are standard MAUI controls.

## Getting Started

### Prerequisites and Platforms

- .NET 11 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `CommunityToolkit.Mvvm`, `Syncfusion.Maui.Core` and `Syncfusion.Maui.Maps`.
- An authorized Syncfusion license where required for your use. Set `SYNCFUSION_LICENSE_KEY` if a trial banner appears.

The project targets `net11.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net11.0-windows10.0.19041.0` on Windows. Apple targets need a supported macOS toolchain.

### Configure Azure OpenAI

Set these environment variables before you launch the app. The code contains no endpoint or key.

| Setting | Environment variable |
| --- | --- |
| Endpoint, for example `https://my-resource.openai.azure.com/` | `AZURE_OPENAI_ENDPOINT` |
| Deployment name | `AZURE_OPENAI_DEPLOYMENT_NAME` |
| API key | `AZURE_OPENAI_API_KEY` |

Make the values available to the app process, not only to a separate terminal. Packaged mobile apps may not inherit shell variables, so use a development configuration that fits your target. If a value is missing, the status banner names the setting to fix.

Do not ship a long-lived key inside a client app. Call Azure OpenAI through a backend you control.

### Restore, Build, and Run

From the repository root:

```text
dotnet restore "AI Solutions/Map/GeoServiceAvailability/GeoServiceAvailability.slnx"
dotnet build "AI Solutions/Map/GeoServiceAvailability/GeoServiceAvailability/GeoServiceAvailability.csproj" -f net11.0-android
```

Select another supported target on its required build host. In Visual Studio, open `GeoServiceAvailability.slnx`, pick a target and press F5.

Then try these searches:

- Show healthcare availability across Chennai.
- Which regions have poor healthcare availability?
- Which areas have fewer hospitals?
- Show sports facility availability. / Which regions have limited playgrounds?
- Show education availability. / Which areas have fewer schools?
- Show public transport accessibility. / Where are bus stops limited?

### Project Structure and Troubleshooting

| Path | Purpose |
| --- | --- |
| `GeoServiceAvailability/Services/AIAvailabilityService.cs` | Query interpretation and regional classification requests. |
| `GeoServiceAvailability/Services/AIResponseValidator.cs` | Validation of both AI responses. |
| `GeoServiceAvailability/Services/AvailabilityAnalysisService.cs` | Facility filtering, metrics and baseline score. |
| `GeoServiceAvailability/Services/MapVisualizationService.cs` | Region colors and legend. |
| `GeoServiceAvailability/Services/LocationDataService.cs` | Loads regions and facilities. |
| `GeoServiceAvailability/Services/AzureBaseService.cs` | Azure OpenAI configuration and client creation. |
| `GeoServiceAvailability/Models/` | Region, facility, intent, result and map item models, plus `ServiceCatalog`. |
| `GeoServiceAvailability/ViewModels/MainViewModel.cs` | Search flow, cancellation and shared selection state. |
| `GeoServiceAvailability/Views/` | `MainPage` with the map and panels, and the `RegionCard` view. |
| `GeoServiceAvailability/Resources/Raw/` | `chennai-regions.geojson`, `regions.json` and `facilities.json`. |

If the banner reports a configuration error, check all three environment variables. If a search fails with a timeout, retry and confirm that the deployment name is correct. See [Syncfusion Maps](https://help.syncfusion.com/maui/maps/getting-started), [system requirements](https://help.syncfusion.com/maui/system-requirements) and the [Azure AI documentation](https://learn.microsoft.com/azure/foundry/).

## Responsible AI Considerations

Search text and the calculated region metrics are sent to Azure OpenAI. Do not enter personal or confidential information. The sample data is fictional, so do not use the results for real decisions about services or resources. Treat the classes and insights as suggestions, and have a person review them before acting.

## Limitations

- The regions are illustrative polygons, and distances are straight-line Haversine distances, not travel times.
- Results depend on how the model reads the query. A wrong reading gives a wrong filter.
- The sample covers eight regions, four categories and 60 facilities. It has no way to load other data.
- Zoom buttons set `MapZoomPanBehavior.ZoomLevel`. After a pinch or wheel zoom, button steps start from the last value set through the property.
- Azure credentials are required for analysis. There is no offline fallback.
