# AI-Powered Requirement Conflict Detector

Status: Draft
Version: 1.0
Application type: AI Solution Showcase
Platform: .NET MAUI
Primary control: Syncfusion DataGrid
AI capability: Conflict Detection only
Target audience: Business Analysts, Solution Architects, Product Managers, Enterprise Architects
Related: none (self-contained project spec)

## Positioning statement

AI-Powered Requirement Conflict Detector is a focused AI solution that helps teams discover contradictory requirements before they become development issues. By combining AI-powered conflict reasoning with the structured review capabilities of Syncfusion DataGrid, the solution provides a simple, practical, and highly demonstrable enterprise workflow where AI analyzes relationships between requirements and surfaces conflicts directly within the grid for rapid review and resolution.

## Problem

Large projects collect requirements from multiple stakeholders, departments, and documents. Requirements are usually reviewed one at a time, so contradictions are found late.

Late conflicts cause:

- Rework
- Scope changes
- Development delays
- Testing failures
- Stakeholder disputes

Example that must be detectable:

- R001: Guest users can access reports.
- R015: Authentication is required for all reports.

Both cannot be enforced at the same time. The product must detect that conflict and explain why.

## Solution

Users import a requirement set (Excel or CSV), review it in a Syncfusion DataGrid, run a single AI analysis that looks for contradictions across the set, review only the conflicting pairs (Requirement A, Requirement B, status, and explanation) in a conflict-pair grid, open a pair for full detail and a suggested resolution, and export an Excel or PDF report. The final output shows conflict pairs only, not every imported requirement. The AI response must be structured JSON; non-JSON responses are failures. For large datasets, the analyzer may first identify potentially conflicting requirements and then validate only those candidate pairs.

The DataGrid is the hero workspace. Users spend most of their time reviewing conflicts, filtering, searching, and reading explanations. No dashboards or extra visualizations.

Storage is in-memory only for the current session. There is no SQLite database and no other database.

## In scope

- Import requirement data (XLSX and CSV)
- Hold the imported set in memory
- Run AI-based conflict analysis (cross-requirement contradiction detection only)
- Show contradictory pairs only (not every imported requirement), with explanations and suggested resolutions
- Filter, sort, and search findings in the DataGrid
- Require a structured JSON AI response; treat non-JSON responses as analysis failures
- For large datasets, optionally identify candidate pairs first and validate only those pairs
- Export conflict reports (Excel and PDF)

## Out of scope

These capabilities are not included, so the showcase stays on one AI capability:

- Duplicate detection
- Anomaly detection
- Predictive data entry
- Requirement categorization
- Requirement summarization
- Risk prediction
- Dependency analysis
- Impact analysis
- SQLite or any other database, file-backed repository, or persistence across process restarts
- Dashboards and advanced visualizations beyond optional KPI counts

## Users

- Business Analysts
- Solution Architects
- Product Managers
- Enterprise Architects

## User workflow

1. **Import requirements** from Excel or CSV.
2. **Review imported data** in the DataGrid (Requirement ID, Requirement Text).
3. **Detect conflicts.** The user clicks Detect Conflicts. AI analyzes the full in-memory set and identifies contradictions.
4. **Review findings** in the conflict-pair grid. The final output shows only conflict pairs (Requirement A, Requirement B, Status, Explanation), not every imported requirement. Filter, search, and open a pair for detail.
5. **Export results** as Excel or PDF.

## User stories

### US-1: Import requirements

As a business analyst, I want to import requirements from Excel or CSV so that I can analyze a stakeholder set without retyping it.

Acceptance checks:

- XLSX and CSV are accepted.
- The file must contain columns Requirement ID and Requirement Text (header match is case-insensitive; extra columns are ignored).
- A file missing either required column is rejected with a clear validation message and does not replace the current in-memory set.
- Empty rows and rows with a blank ID or blank text are skipped and counted in the import summary.
- Duplicate IDs in one file: the first row wins; later rows are skipped and counted.
- A successful import replaces the previous in-memory requirement set and clears previous conflict results.
- After import, the grid shows Requirement ID and Requirement Text for every accepted row.
- Closing the app or restarting the process clears all imported data (nothing is written to a database or requirement store on disk).

### US-2: Review the imported set before analysis

As a product manager, I want to see the imported requirements in the DataGrid so that I can confirm the set before running AI.

Acceptance checks:

- Before analysis, the hero grid shows the imported requirements (Requirement ID and Requirement Text) so the user can confirm the set. Conflict columns are not shown as findings yet.
- Optional KPI cards, if shown, display Total Requirements equal to the in-memory count, Conflicts Found as 0 or "—", and Requirements Reviewed as 0 until analysis completes.
- The user can sort by Requirement ID before analysis.

### US-3: Detect conflicts with AI

As a solution architect, I want to run conflict detection on the full requirement set so that contradictory rules are found before development starts.

Acceptance checks:

- Detect Conflicts is available only when at least two requirements are in memory. With fewer than two, the action is disabled or shows a message and does not call the model.
- The analyzer receives the full in-memory set (ID + text), not a single row.
- The model is instructed only to find contradictions, opposing business rules, and mutually exclusive requirements. It must not categorize, summarize, score risk, find duplicates, or predict missing text.
- Analysis of up to 100 requirements completes in under 30 seconds under normal connectivity, or the UI shows a busy state and a timeout/failure message without corrupting the requirement set.
- Each returned conflict names Requirement A, Requirement B, status Conflict, a business-language explanation, and a suggested resolution.
- The model response must be structured JSON. Non-JSON responses are treated as failures (the requirement set stays loaded; the user can retry). An explicit empty JSON conflict list is a successful run with zero conflicts.
- Pairs are unordered for identity: (A, B) and (B, A) are the same conflict and are stored once.
- A requirement may participate in more than one conflict.
- Requirements with no conflict are omitted from the final output. The grid after a successful run shows only conflict pairs, not every imported requirement.
- If the model returns an ID that is not in the set, that pair is dropped.
- If the model call fails, existing requirements stay loaded and the user can retry.
- Results live only in memory.
- For large datasets, the analyzer may first ask the model to identify potentially conflicting requirements and then validate only those candidate pairs. The validated result is still a conflict-pair list in the same JSON shape. The two-step path is optional; a single full-set analysis remains valid for sets within the size target.

### US-4: Review findings in the DataGrid

As an enterprise architect, I want AI findings in the DataGrid so that I can filter, search, and read explanations without leaving the grid.

Acceptance checks:

- After a successful analysis, the final output shows only conflict pairs. Requirements with no conflict are not listed in that grid.
- Conflict-pair grid columns, in order: Req A, Req B, Status, Explanation.

Example of the conflict-pair grid:

| Req A | Req B | Status | Explanation |
| --- | --- | --- | --- |
| R001 | R015 | Conflict | Authentication contradiction |
| R001 | R028 | Conflict | Retention violation |

- Each row is one unique conflict pair. A requirement that conflicts with more than one other requirement appears on more than one row (as R001 does above). The grid must not drop extra pairs.
- Status for every displayed row is Conflict. There is no No Conflict row in the final output.
- Conflict rows use a red row highlight. The pre-analysis import review grid is not highlighted as conflicts.
- Filter and search operate on the conflict-pair list (search matches requirement IDs, the underlying requirement texts, and Explanation) and return in under 1 second for 100 rows.
- Sort: Req A; Req B; Status.
- Optional KPI cards after a successful run: Total Requirements, Conflicts Found (count of unique conflict pairs), Requirements Reviewed (count of requirements included in the last run).

### US-5: Open conflict details

As a business analyst, I want the full pair, explanation, and suggested resolution so that stakeholders can decide how to resolve the contradiction.

Acceptance checks:

- Selecting a conflict opens Conflict Details (or an equivalent detail surface) with:
  - Requirement A: ID and original text
  - Requirement B: ID and original text
  - AI Explanation
  - Suggested Resolution
- If the row has multiple conflicts, the user can move between pairs without leaving the detail surface.
- No Conflict rows do not present a fabricated explanation.

### US-6: Export a conflict report

As a product manager, I want to export findings to Excel and PDF so that I can share them with stakeholders.

Acceptance checks:

- Export is available after at least one successful analysis. Before that, export is disabled or explains that there is nothing to export.
- Excel and PDF both include, for each conflict pair: Requirement A ID and text, Requirement B ID and text, explanation, suggested resolution.
- Non-conflict requirements may be listed in a second section or omitted; the conflict section must be complete.
- Export of up to 100 requirements finishes in under 10 seconds.
- Export reads from memory only. It does not create a database.

## Screens

### Screen 1: Requirement Import

Purpose: upload requirements.

Features:

- Import Excel
- Import CSV
- Preview data (can be the same grid as the hero screen before analysis)

Actions (buttons):

- Import Requirements
- Detect Conflicts
- Export Report

### Screen 2: Conflict Detection Grid (hero screen)

Purpose: primary analysis workspace. This is where users spend most of their time.

Before analysis, the same DataGrid may show the imported set (Requirement ID, Requirement Text) so the user can confirm the data. After a successful analysis, the final output replaces that view with conflict pairs only. It does not list every imported requirement.

Conflict-pair grid columns:

| Column | Notes |
| --- | --- |
| Req A | First requirement ID in the pair |
| Req B | Second requirement ID in the pair |
| Status | Conflict |
| Explanation | Model explanation for the pair |

Example:

| Req A | Req B | Status | Explanation |
| --- | --- | --- | --- |
| R001 | R015 | Conflict | Authentication contradiction |
| R001 | R028 | Conflict | Retention violation |

DataGrid features:

- Final output: conflict pairs only (no No Conflict rows)
- Sorting: Req A; Req B; Status
- Search: requirement IDs, requirement text, Explanation
- Conditional formatting: Conflict rows = red row highlight

Optional KPI cards (not a dashboard):

- Total Requirements
- Conflicts Found
- Requirements Reviewed

### Screen 3: Conflict Details

Purpose: review one conflict pair in full.

Sections:

- Requirement A — original text
- Requirement B — conflicting text
- AI Explanation — reason for the conflict
- Suggested Resolution — proposed action for stakeholders

## Functional requirements

### FR-01 Requirement import

Import requirement datasets.

Supported formats: XLSX, CSV.

Required columns:

| Column |
| --- |
| Requirement ID |
| Requirement Text |

Validation rules are the acceptance checks on US-1.

### FR-02 Requirement repository

Store imported requirements for the current session so analysis and the grid can read them.

Storage: **in-memory only**.

- No SQLite.
- No other database engine.
- No requirement or conflict tables on disk.
- Process exit clears the repository.
- A new successful import replaces the previous set and clears prior conflict results.
- Repository operations are synchronous from the UI's point of view except the AI call and file pickers.

Repository operations (logical interface `IRequirementRepository`):

- `ReplaceAll(requirements)` — replace the set; clear conflicts
- `GetAll()` — current requirements
- `GetById(id)` — one requirement or none
- `Count()` — current count

### FR-03 AI conflict detection

Analyze the requirement set and identify contradictions.

Inputs: the full in-memory requirement set (ID + text).

Outputs per conflict pair:

- Conflict status (conflict detected)
- Conflicting requirement ID
- AI explanation
- Suggested resolution

The AI decides that two requirements conflict when they:

- Cannot coexist
- Enforce opposing rules
- Violate one another
- Create a business inconsistency

Response contract: the model must return structured JSON. Non-JSON responses are treated as failures. The implementation must not treat prose, markdown tables, or partial JSON as a successful empty result.

JSON shape (field names may be mapped by the parser; the payload must be JSON):

```json
{
  "conflicts": [
    {
      "requirementA": "R001",
      "requirementB": "R015",
      "status": "Conflict",
      "explanation": "Authentication contradiction",
      "suggestedResolution": "Require authentication for report access and remove guest access."
    }
  ]
}
```

An object with `"conflicts": []` is a successful analysis with no pairs. Anything that is not valid JSON is a failed analysis.

Large datasets: the analyzer may first ask the model to identify potentially conflicting requirements, then validate only those candidate pairs. Candidate identification is an intermediate step. Only validated pairs appear in the final JSON conflict list and in the grid. A single-pass analysis of the full set remains acceptable within the dataset-size target.

Examples the showcase dataset must include and the detector should be able to explain (wording may vary; the contradiction must be recognized):

1. Guest users can access reports **vs** Authentication is required for all reports.  
   Explanation theme: anonymous access contradicts mandatory authentication.
2. Users can permanently delete records **vs** Records must be retained for seven years.  
   Explanation theme: permanent deletion violates retention.
3. Passwordless authentication is mandatory **vs** Username and password authentication is required.  
   Explanation theme: the authentication methods are mutually exclusive mandates.

Non-conflicting sample (must not be forced into a conflict with each other):

- Users can export reports to PDF.
- Reports must be watermarked before export.

These two constrain export; they do not contradict each other.

Logical interface `IConflictAnalyzer`:

- `AnalyzeAsync(requirements, cancellationToken)` → conflict pairs (requirement A ID, requirement B ID, explanation, suggested resolution)

The UI maps each validated pair onto one conflict-pair grid row after analysis. Requirements that are not in any pair are omitted from the final output.

### FR-04 Conflict details

Display pair details: Requirement A, Requirement B, conflict reason, suggested resolution. See US-5.

Logical read model `ConflictResult`:

- RequirementId (Req A)
- ConflictingRequirementId (Req B)
- Status (`Conflict` for every stored pair)
- Explanation
- SuggestedResolution

The final grid is one row per `ConflictResult`. It does not aggregate pairs onto a requirement row and does not emit No Conflict rows. The detail screen shows one pair at a time.

### FR-05 Export report

Export conflict findings to Excel and PDF. See US-6.

Logical interface `IConflictReportExporter`:

- `ExportExcelAsync(requirements, conflicts, destination)`
- `ExportPdfAsync(requirements, conflicts, destination)`

## Data model

In-memory types only. No ORM, no migrations.

```csharp
public class Requirement
{
    public string Id { get; set; }
    public string RequirementText { get; set; }
}

public class ConflictResult
{
    public string RequirementId { get; set; }
    public string ConflictingRequirementId { get; set; }
    public string Status { get; set; }
    public string Explanation { get; set; }
    public string SuggestedResolution { get; set; }
}
```

Session state (also in memory):

- Requirement list
- Conflict result list from the last successful run
- Analysis state: Idle, Running, Succeeded, Failed
- Last error message (if Failed)

## AI processing flow

```text
Import Requirements
        │
        ▼
In-memory requirement repository
        │
        ▼
AI conflict analysis
        │
        ▼
Conflict pair detection
        │
        ▼
Explanation and suggested resolution
        │
        ▼
DataGrid visualization
        │
        ▼
Export report (Excel / PDF)
```

## AI prompt design

Conflict detection prompt (the only analysis prompt):

```text
You are a Senior Business Analyst.

Review the supplied requirements.

Identify:
- Contradictions
- Opposing business rules
- Mutually exclusive requirements

Do not identify duplicates, anomalies, categories, summaries, risks, dependencies, or impacts.
Do not invent requirement IDs. Use only IDs from the supplied set.
Treat a pair once (do not return both A-vs-B and B-vs-A).
Return only conflict pairs. Omit requirements that do not conflict.

Return structured JSON only. Non-JSON responses are failures.
Do not wrap the JSON in markdown. Do not add prose before or after the JSON.

JSON schema:
{
  "conflicts": [
    {
      "requirementA": "<ID>",
      "requirementB": "<ID>",
      "status": "Conflict",
      "explanation": "<business language, no implementation design>",
      "suggestedResolution": "<stakeholder action, not code>"
    }
  ]
}

If there are no conflicts, return {"conflicts":[]}.

Requirements:
{Requirements}
```

`{Requirements}` is the in-memory set rendered as ID plus text, one requirement per line.

The implementation must parse the model output into `ConflictResult` records. The response must be structured JSON. Non-JSON responses are treated as failures, not as a silent empty success. An explicit JSON empty conflict list is a successful analysis with zero pairs.

For large datasets, the analyzer may first ask the model to identify potentially conflicting requirements and then validate only those candidate pairs. The validation call uses the same JSON contract and returns only confirmed conflict pairs.

## Mock dataset

Ship a built-in sample the user can load without a file, so the showcase runs offline from the model only (the sample itself needs no database).

Recommended size: 50–100 requirements. That volume is enough to demonstrate AI reasoning, DataGrid filtering, sorting, search, and review of a large set.

The sample must include at least:

- Guest users can access reports.
- Authentication is required for all reports.
- Users can permanently delete records.
- Records must be retained for seven years.
- Passwordless authentication is mandatory.
- Username and password authentication is required.
- Users can export reports to PDF.
- Reports must be watermarked before export.

Remaining rows are additional plausible business requirements, some of which may conflict and some of which must not. After analysis, the conflict-pair grid shows only the conflicting pairs (Status = Conflict). Requirements that do not conflict are omitted from that final output.

Loading the sample uses the same import path as a file: it replaces memory and clears previous conflicts.

## Non-functional requirements

| Requirement | Target |
| --- | --- |
| Dataset size | Up to 100 requirements |
| Analysis time | Under 30 seconds |
| Export time | Under 10 seconds |
| Search response | Under 1 second |
| Platform | .NET MAUI |
| Persistence | In-memory session only; no database |
| Hero control | Syncfusion DataGrid |
| AI scope | Conflict detection only |

## Supporting controls

Buttons:

- Import Requirements
- Detect Conflicts
- Export Report

Optional KPI cards only (no charts):

- Total Requirements
- Conflicts Found
- Requirements Reviewed

## Implementation decisions

Modules (names, not file paths). All of them belong to this project.

- **Import module** — file picker, XLSX/CSV parse, column validation, row cleanup, hands a requirement list to the repository. Also loads the built-in sample through the same replace path.
- **In-memory repository** — holds requirements and the last conflict list for the process lifetime. Implements `IRequirementRepository` plus conflict get/replace/clear. No database adapter.
- **Conflict analyzer** — builds the prompt, calls the configured AI provider, requires structured JSON, validates IDs, deduplicates pairs, returns `ConflictResult` records. Implements `IConflictAnalyzer`. For large datasets it may identify candidate pairs first and validate only those pairs. Non-JSON responses fail the analysis.
- **Grid workspace** — Syncfusion DataGrid binding. Before analysis, shows the imported set. After analysis, shows only conflict pairs (Req A, Req B, Status, Explanation). Sort, search, red row highlight, KPI counts, and navigation into details.
- **Conflict details** — reads one or more pairs for a selected requirement from memory and shows texts, explanation, and suggested resolution.
- **Report exporter** — builds Excel and PDF from the in-memory conflict list. Implements `IConflictReportExporter`.
- **Session coordinator** — wires button commands to import, analyze, and export; owns analysis state (Idle / Running / Succeeded / Failed) so the grid does not mix old conflicts with a new set.

Interfaces between modules:

- Import → repository: `ReplaceAll`
- Analyzer ← repository: `GetAll`
- Analyzer → repository: replace conflict results
- Grid and details ← repository: requirements and conflicts
- Exporter ← repository: requirements and conflicts

AI provider credentials are configuration, not stored requirements. The spec does not require a particular vendor beyond a chat completion that can follow the conflict prompt. If no credential is configured, Detect Conflicts fails with a configuration message and leaves the imported set intact.

## Testing decisions

| Seam | What the tests prove |
| --- | --- |
| Import parser (XLSX and CSV fixtures, no UI) | Required columns enforced; extras ignored; blank and duplicate IDs skipped; valid rows become requirements |
| `IRequirementRepository` | Replace clears prior conflicts; get/count match the last replace; nothing is written to a database |
| Conflict result normalizer (model text or structured fixture in, pairs out) | Unknown IDs dropped; A/B duplicates collapsed; multiple conflicts per ID preserved as separate pairs; explicit JSON empty list is success; non-JSON and garbage text are failures |
| Analyzer prompt builder | Prompt includes every requirement ID and text, forbids out-of-scope AI tasks, and requires structured JSON conflict pairs only |
| Grid projection | Final output is conflict pairs only (Req A, Req B, Status, Explanation); non-conflicts omitted; conflict rows flagged for red highlight; search matches IDs, text, and explanation |
| Exporter | Excel and PDF contain every stored pair's IDs, texts, explanation, and resolution |
| Sample loader | Sample size is between 50 and 100 and includes the eight required sentences |

UI tests are not required for this spec. The seams above are enough to prove import, memory, conflict mapping, and export.

## Success criteria

Business:

- Requirement conflicts are automatically identified
- Stakeholders can review conflicts before development begins
- Conflicts are explained in business-friendly language

Technical:

- AI findings are displayed in Syncfusion DataGrid
- Filtering and searching work within the targets above
- Reports can be exported to Excel and PDF
- Storage is in-memory only

Showcase:

- DataGrid is the hero control
- AI performs meaningful cross-row reasoning
- Workflow stays import → detect → review → export
- The solution does not cover duplicate detection, anomaly detection, or predictive entry
