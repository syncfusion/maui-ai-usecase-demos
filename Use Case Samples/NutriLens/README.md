# NutriLens

![NutriLens Demo](nutrilens.gif)

## Overview

NutriLens is a .NET MAUI food-label analysis sample. Users capture or choose a product image, review extracted ingredients, and view an analysis personalized with dietary preferences.

The app also stores scan history and presents nutrition and score trends. Azure OpenAI supports image extraction, ingredient analysis, and a daily insight; local data supports sample scans and fallback messaging.

## AI Capabilities

### Label Text Extraction

`IngredientImageExtractionService` sends a base64 label image to Azure OpenAI with high detail. The prompt requests the full ingredient statement and visible nutrition facts without estimating unreadable values. Unclear text is marked `[unclear]`; an absent section is marked `Not visible`. Users review the extracted text before analysis.

### Personalized Ingredient Analysis

`AzureOpenAIIngredientService` sends reviewed ingredients and saved dietary goals, allergies, and health considerations. The model returns JSON with a score, explanation, confidence, recommendation, summary, risk attributes, allergens, additives, nutrition, and per-ingredient breakdown.

The app clamps the score to 0–100 and derives the category locally: Excellent (80+), Good (60+), Moderate (40+), Poor (20+), or Unknown. Missing lists and nutrition are normalized. Empty, malformed, or failed responses show an analysis error.

### Daily Insight and Fallback

The dashboard requests a two-sentence insight using scan counts, average score, healthiest and least healthy products, five recent products, frequently flagged ingredients, and average protein and sugar. A successful response is cached for the day. Failed calls show fixed fallback text and may retry later; an exception also has a separate fallback sentence. The insight prompt uses a fixed Alex profile, sugar-reduction goal, and diabetes-friendly focus rather than the saved profile. Bundled Oats, Yogurt, and Chips analyses are static and do not call AI.

## Key Features

### Scan and Review

Android and iOS use the camera or image picker; Windows and Mac Catalyst use a file picker. The chosen image is copied to app cache. The review page lets users edit extracted text, add missing ingredients, delete entries, and reject empty names or duplicates before analysis.

The scan page shows extraction status and a busy indicator. Its flash button changes only its icon. Retake returns to scanning, while Analyze Now sends the reviewed items and profile.

### Results, History, and Trends

The result page shows a score gauge, recommendation, summary, positive and negative attributes, metabolic conflict, and ingredient risks. Users can save results to JSON history with the image stored in a `scan-images` folder. Search and date chips filter the history.

History combines saved scans with three bundled sample scans and reloads when the page appears. Saving the same product with the same score updates its entry. Trends cover 7, 30, or 90 days and plot up to 12 recent scans. If no scan matches the chosen period, all scans are used. Trend calculations are local and do not call AI.

### Preferences and Navigation

Users can set dietary goals, allergies, vegan or dairy-free preferences, and diabetes or hypertension considerations. These preferences save to device `Preferences` and are sent in analysis prompts. The profile photo is local; the avatar uses Alex initials by default. Dashboard and profile use the fixed name Alex; sign out returns to the dashboard but does not clear data.

## AI Workflow

```text
Label Image
     ↓
Azure OpenAI Image Extraction
     ↓
User Reviews Extracted Text
     ↓
Ingredients + Dietary Preferences
     ↓
Azure OpenAI Structured Analysis
     ↓
Result + Local History and Trends
```

## AI Models and Services

### Providers and Data Services

Azure OpenAI handles image extraction, structured ingredient analysis, and chat-completion daily insights. `AzureOpenAIConfig` supplies endpoint, deployment, and key settings. `SampleIngredientAnalysisService` supplies static demo results; daily insight cache and scan-history services store local data.

### Application Architecture

| Component | Purpose |
| --- | --- |
| `Views/` | Scan, review, result, dashboard, history, trends, and profile pages. |
| `ViewModels/` | Scan, review, dashboard, history, trends, and profile state. |
| `AIService/` | Image extraction and ingredient analysis. |
| `Services/` | Daily insights, cache, image picker, preferences, and history. |
| `Models/` | Ingredient, nutrition, profile, history, and trend data. |

## Syncfusion Controls Used

- `SfRadialGauge` and `SfCircularProgressBar` — analysis scores.
- `SfCartesianChart` — health trends.
- `SfLinearProgressBar` — nutrition totals.
- `SfListView` — scans and ingredient details.
- `SfChipGroup` and `SfSwitch` — preferences and filters.
- `SfPopup` and `SfTextInputLayout` — add-item forms.
- `SfAvatarView`, `SfButton`, and `SfBusyIndicator` — profile, actions, and status.

## Getting Started

### Prerequisites

- .NET 10 SDK and MAUI workload for the target platform.
- Syncfusion packages referenced by `NutriLens.csproj`.
- Camera or file-picker support.
- Azure OpenAI credentials with image input for live extraction and analysis.

### Supported Platforms

- Android: `net10.0-android`.
- iOS and Mac Catalyst: require macOS and the Apple toolchain.
- Windows: `net10.0-windows10.0.19041.0`, on Windows.

### Configure AI and Licensing

Set environment variables before launch:

| Variable | Purpose |
| --- | --- |
| `NUTRILENS_AZURE_OPENAI_ENDPOINT` | HTTPS endpoint. |
| `NUTRILENS_AZURE_OPENAI_DEPLOYMENT` | Vision-capable deployment. |
| `NUTRILENS_AZURE_OPENAI_API_KEY` | Azure API key. |
Placeholder values fail validation. Do not commit keys. For Syncfusion licensing, replace the commented registration call in `NutriLens/MauiProgram.cs` with your license key; the app does not read `SYNCFUSION_LICENSE_KEY`.

### Restore, Build, and Run

From `Use Case Samples/NutriLens`:

```text
dotnet restore NutriLens/NutriLens.csproj
dotnet build NutriLens/NutriLens.csproj -t:Run -f net10.0-android
```

Use the Windows target on Windows; iOS and Mac Catalyst require macOS. Scan a label, review the extracted text, and then run the analysis.

### Project Structure

`NutriLens/` contains `AIService/`, `Services/`, `Models/`, `Helpers/`, `ViewModels/`, `Views/`, platform files, and app resources.

### Troubleshooting and Documentation

- **Configuration error:** Check endpoint, deployment, and API-key variables.
- **Extraction fails:** Improve image clarity and verify vision support.
- **Fallback daily insight:** The live insight failed; a later visit can retry.
- **Build fails:** Check .NET 10 SDK and platform workloads.

Documentation: [Azure OpenAI](https://learn.microsoft.com/azure/ai-services/openai/), [.NET MAUI](https://learn.microsoft.com/dotnet/maui/), and [Syncfusion MAUI Controls](https://help.syncfusion.com/maui/introduction/overview).

## Responsible AI Considerations

Images, extracted text, and selected dietary preferences are sent to Azure OpenAI in live mode. Avoid sensitive health information. Scores, ingredient risks, nutrition values, and daily insights may be incomplete or wrong; they are not medical or allergy guidance.

Check findings against the physical package. The app cannot verify cross-contact, diagnose a condition, or replace advice from a qualified health professional.

## Limitations

- Live extraction and analysis require valid Azure settings and a vision-capable deployment.
- Image quality affects extraction.
- Sample products use static analysis rather than AI.
- History is stored locally and is not cloud-synchronized.
- Trends are computed from saved and bundled scans.
- If a selected trend period has no scans, all scans are shown.
