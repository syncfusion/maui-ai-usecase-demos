# AI-Powered Geographic Service Availability Visualization with .NET MAUI Maps

## Overview

This sample turns a natural-language question such as "Which regions have poor healthcare availability?" into a Syncfusion `SfMaps` shape-layer map. Eight demonstration regions of Chennai are colored green, yellow or red by service availability, and selecting a region shows its metrics and an AI-written insight.

It is a single-page control integration demo, not a planning tool. All data is demonstration data: 60 fictional facilities, synthetic populations, and simplified service zones that are not official administrative boundaries.

## AI Capabilities

One service, `AIAvailabilityService`, makes two Azure OpenAI calls:

1. **Query interpretation.** The model returns the service category, an optional facility subtype and the analysis intent (`GeneralAvailability` or `LowAvailability`). Unsupported categories, invalid subtypes and multi-category questions are rejected with a message.
2. **Regional classification.** C# sends the model the metrics it calculated for all eight regions. The model classifies each region as High, Moderate or Low and writes a short insight that cites those metrics.

The model never sees the facility list and never calculates a number. C# validates every response before anything reaches the map: exactly eight known region IDs, no duplicates, only `High`, `Moderate` and `Low`, a non-empty insight, and no classification more than one step away from the C# baseline (a region with no facilities can never be High). An invalid response is rejected and the existing map is left unchanged.

## Key Features

- Four service categories analyzed with one rubric: Healthcare, Sports, Education and Public Transport.
- Subtype filtering, for example "Which areas have fewer hospitals?" analyzes hospitals only.
- One `MapShapeLayer`, loaded once from local GeoJSON and reused for every search. Only the data items, and with them the shape fill colors, change.
- All regions start neutral gray. A dynamic legend is titled for the active category, for example "Education Availability".
- Map selection, region cards and the metrics panel share one selected region ID. The selected shape keeps its availability fill and gets a distinct indigo border.
- Zoom and pan by gesture or mouse wheel, plus zoom buttons.
- Responsive single page: two columns (35% panel, 65% map) on wide windows, and a map-focused layout with a collapsible insights panel on phones.
- Repeated searches cancel or ignore the outdated request.

## Metrics and Baseline

`AvailabilityAnalysisService` calculates, per region:

| Metric | Calculation |
| --- | --- |
| Matching facilities | Count of matching facilities inside the region |
| Facilities per 10,000 residents | `FacilityCount / Population × 10000` |
| Nearest facility | Haversine distance from the region's reference point to the nearest matching facility, which may be in another region |

The baseline score is `0.6 × density + 0.4 × (1 − distance)`, where both values are min-max scaled across the eight regions. A score of 0.70 or more is High, 0.40 or more is Moderate, and anything lower is Low. The same rubric applies to every category. If no matching facility exists anywhere, the app shows a no-data message and keeps the map gray; it never invents a distance or a class.

## AI Workflow

```text
Search query
      ↓
AIAvailabilityService: interpret query  →  category, subtype, intent (validated)
      ↓
AvailabilityAnalysisService: filter facilities, density, distance, baseline
      ↓
AIAvailabilityService: classify regions + insights (validated against the baseline)
      ↓
MapVisualizationService: colors and legend
      ↓
SfMaps shape layer + insight cards
```

## Syncfusion Controls Used

| Control | Purpose |
| --- | --- |
| `SfMaps` with `MapShapeLayer` | GeoJSON region shapes, `ShapeColorValuePath` color binding, selection and data labels |
| `MapZoomPanBehavior` | Zoom and pan |

APIs were checked against the installed `Syncfusion.Maui.Maps` assembly: `ShapesSource` (`MapSource.FromStream`), `DataSource`, `ShapeDataField`, `PrimaryValuePath`, `ShapeColorValuePath`, `EnableSelection`, `SelectedItems`, `SelectedShapeFill/Stroke/StrokeThickness`, `ShapeSelected`, `DataLabelSettings` and `MapZoomPanBehavior`. The map uses no tile server, so it needs no network access.

## Project Structure

```text
GeoServiceAvailability/
  Models/       RegionModel, FacilityModel, SearchIntentModel, RegionAvailabilityModel, MapRegionItem, ServiceCatalog
  Services/     AIAvailabilityService, AIResponseValidator, AvailabilityAnalysisService,
                LocationDataService, MapVisualizationService, AzureBaseService (configuration)
  ViewModels/   MainViewModel
  Views/        MainPage, RegionCard
  Resources/Raw chennai-regions.geojson, regions.json, facilities.json
```

## Getting Started

### Prerequisites

- .NET 11 SDK and the .NET MAUI workload for your target.
- An Azure OpenAI resource with a chat deployment.
- NuGet access to `Azure.AI.OpenAI`, `CommunityToolkit.Mvvm`, `Syncfusion.Maui.Core` and `Syncfusion.Maui.Maps`.
- A Syncfusion license where required. Set `SYNCFUSION_LICENSE_KEY` if you see a trial banner.

The project targets `net11.0-android`, adds iOS and Mac Catalyst on non-Linux hosts, and adds `net11.0-windows10.0.19041.0` on Windows. iOS and Mac Catalyst need a macOS toolchain.

### Configure Azure OpenAI

Set these environment variables before launching the app. Nothing is hardcoded.

| Setting | Environment variable |
| --- | --- |
| Endpoint, for example `https://my-resource.openai.azure.com/` | `AZURE_OPENAI_ENDPOINT` |
| Deployment name | `AZURE_OPENAI_DEPLOYMENT_NAME` |
| API key | `AZURE_OPENAI_API_KEY` |

If a value is missing, the status banner says what to fix and offers Retry. Do not ship a production key inside a client app; call Azure OpenAI through a backend you control.

### Build and Run

```bash
dotnet restore GeoServiceAvailability.slnx
dotnet build GeoServiceAvailability/GeoServiceAvailability.csproj -f net11.0-android
dotnet build GeoServiceAvailability/GeoServiceAvailability.csproj -f net11.0-windows10.0.19041.0 -t:Run
```

Use the target framework for your platform. In Visual Studio, open `GeoServiceAvailability.slnx`, pick a target and press F5.

## Example Searches

- Show healthcare availability across Chennai.
- Which regions have poor healthcare availability?
- Which areas have fewer hospitals?
- Show sports facility availability. / Which regions have limited playgrounds?
- Show education availability. / Which areas have fewer schools?
- Show public transport accessibility. / Where are bus stops limited?

## Limitations

- The regions are illustrative polygons, and distances are straight-line Haversine distances, not travel times.
- Results depend on how the model reads the query; a wrong reading gives a wrong filter.
- Zoom buttons set `MapZoomPanBehavior.ZoomLevel`; after a pinch or wheel zoom, the button steps start from the last value set through the property.
