using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConflictDetector.Models;
using ConflictDetector.Services;

namespace ConflictDetector.ViewModels;

public partial class ConflictDetectorViewModel : ObservableObject
{
    private readonly IRequirementRepository _repository;
    private readonly IConflictAnalyzer _analyzer;
    private readonly IConflictReportExporter _exporter;
    private readonly RequirementImporter _importer = new();

    public ObservableCollection<Requirement> ImportedRequirements { get; } = new();
    public ObservableCollection<ConflictPairRow> ConflictPairs { get; } = new();
    public ObservableCollection<ConflictPairRow> VisiblePairs { get; } = new();

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool isDetecting;

    [ObservableProperty]
    private bool isLoadingData;

    [ObservableProperty]
    private bool showConflicts;

    [ObservableProperty]
    private string statusMessage = "Import requirements or load the sample.";

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private int totalRequirements;

    [ObservableProperty]
    private int conflictsFound;

    [ObservableProperty]
    private int requirementsReviewed;

    [ObservableProperty]
    private AnalysisState analysisState = AnalysisState.Idle;

    [ObservableProperty]
    private string lastError = string.Empty;

    [ObservableProperty]
    private ConflictPairRow? selectedPair;

    [ObservableProperty]
    private bool isExportPopupOpen;

    public bool HasRequirements => TotalRequirements > 0;
    public bool ShowRequirementsTable => HasRequirements && !ShowConflicts;
    public bool ShowDataActions => HasRequirements && !IsLoadingData;
    public bool CanDetect => !IsBusy && TotalRequirements >= 2;
    public bool CanExport => !IsBusy && AnalysisState == AnalysisState.Succeeded;

    public ConflictDetectorViewModel(
        IRequirementRepository repository,
        IConflictAnalyzer analyzer,
        IConflictReportExporter exporter)
    {
        _repository = repository;
        _analyzer = analyzer;
        _exporter = exporter;
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanDetect));
        OnPropertyChanged(nameof(CanExport));
        DetectConflictsCommand.NotifyCanExecuteChanged();
        OpenExportPopupCommand.NotifyCanExecuteChanged();
        ExportReportCommand.NotifyCanExecuteChanged();
    }

    partial void OnAnalysisStateChanged(AnalysisState value)
    {
        OnPropertyChanged(nameof(CanExport));
        OpenExportPopupCommand.NotifyCanExecuteChanged();
        ExportReportCommand.NotifyCanExecuteChanged();
    }

    partial void OnShowConflictsChanged(bool value) => OnPropertyChanged(nameof(ShowRequirementsTable));

    partial void OnIsLoadingDataChanged(bool value) => OnPropertyChanged(nameof(ShowDataActions));

    partial void OnTotalRequirementsChanged(int value)
    {
        OnPropertyChanged(nameof(HasRequirements));
        OnPropertyChanged(nameof(ShowRequirementsTable));
        OnPropertyChanged(nameof(ShowDataActions));
        OnPropertyChanged(nameof(CanDetect));
        DetectConflictsCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    private async Task LoadSampleAsync()
    {
        IsLoadingData = true;
        try
        {
            await Task.Yield();
            ApplyImport(SampleRequirements.Build(), skipped: 0, source: "sample");
        }
        finally
        {
            IsLoadingData = false;
        }
    }

    [RelayCommand]
    private async Task ImportFileAsync()
    {
        IsLoadingData = true;
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Import requirements",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".xlsx", ".csv" } },
                    { DevicePlatform.Android, new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "text/csv", "text/comma-separated-values" } },
                    { DevicePlatform.iOS, new[] { "public.comma-separated-values-text", "org.openxmlformats.spreadsheetml.sheet" } },
                    { DevicePlatform.MacCatalyst, new[] { "csv", "xlsx" } }
                })
            });

            if (result is null)
                return;

            await using var stream = await result.OpenReadAsync();
            var imported = _importer.Import(stream, result.FileName);
            ApplyImport(imported.Requirements, imported.SkippedRows, result.FileName);
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            StatusMessage = "Import failed: " + ex.Message;
        }
        finally
        {
            IsLoadingData = false;
        }
    }

    private void ApplyImport(IReadOnlyList<Requirement> requirements, int skipped, string source)
    {
        _repository.ReplaceAll(requirements);
        ImportedRequirements.Clear();
        foreach (var requirement in requirements)
            ImportedRequirements.Add(requirement);

        ConflictPairs.Clear();
        VisiblePairs.Clear();
        ShowConflicts = false;
        AnalysisState = AnalysisState.Idle;
        LastError = string.Empty;
        ConflictsFound = 0;
        RequirementsReviewed = 0;
        TotalRequirements = requirements.Count;
        SelectedPair = null;
        StatusMessage = $"Loaded {requirements.Count} requirement(s) from {source}. Skipped {skipped}.";
    }

    [RelayCommand(CanExecute = nameof(CanDetect))]
    private async Task DetectConflictsAsync()
    {
        if (TotalRequirements < 2)
        {
            StatusMessage = "Import at least two requirements before detecting conflicts.";
            return;
        }

        try
        {
            IsBusy = true;
            IsDetecting = true;
            AnalysisState = AnalysisState.Running;
            LastError = string.Empty;
            StatusMessage = "Detecting conflicts…";
            var results = await _analyzer.AnalyzeAsync(_repository.GetAll());
            _repository.ReplaceConflicts(results);
            AnalysisState = AnalysisState.Succeeded;
            RequirementsReviewed = TotalRequirements;
            PublishPairs(results);
            StatusMessage = results.Count == 0
                ? "Analysis complete. No conflicts found."
                : $"Analysis complete. {results.Count} conflict pair(s).";
        }
        catch (Exception ex)
        {
            AnalysisState = AnalysisState.Failed;
            LastError = ex.Message;
            StatusMessage = ex.Message;
        }
        finally
        {
            IsDetecting = false;
            IsBusy = false;
        }
    }

    private void PublishPairs(IReadOnlyList<ConflictResult> results)
    {
        ConflictPairs.Clear();
        foreach (var result in results)
        {
            var a = _repository.GetById(result.RequirementId);
            var b = _repository.GetById(result.ConflictingRequirementId);
            ConflictPairs.Add(new ConflictPairRow
            {
                ReqA = result.RequirementId,
                ReqB = result.ConflictingRequirementId,
                Status = "Conflict",
                Explanation = result.Explanation,
                SuggestedResolution = result.SuggestedResolution,
                ReqAText = a?.RequirementText ?? string.Empty,
                ReqBText = b?.RequirementText ?? string.Empty
            });
        }

        ConflictsFound = ConflictPairs.Count;
        ShowConflicts = true;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        VisiblePairs.Clear();
        var query = SearchText?.Trim() ?? string.Empty;
        foreach (var pair in ConflictPairs)
        {
            if (query.Length == 0 || Matches(pair, query))
                VisiblePairs.Add(pair);
        }
    }

    private static bool Matches(ConflictPairRow pair, string query) =>
        pair.ReqA.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        pair.ReqB.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        pair.ReqAText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        pair.ReqBText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        pair.Explanation.Contains(query, StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    private void SelectPair(ConflictPairRow? pair) => SelectedPair = pair;

    [RelayCommand]
    private void CloseDetails() => SelectedPair = null;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private void OpenExportPopup()
    {
        if (AnalysisState != AnalysisState.Succeeded)
        {
            StatusMessage = "Run conflict detection before exporting.";
            return;
        }

        IsExportPopupOpen = true;
    }

    [RelayCommand]
    private void CloseExportPopup() => IsExportPopupOpen = false;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportReportAsync(string? choice)
    {
        IsExportPopupOpen = false;
        if (AnalysisState != AnalysisState.Succeeded)
        {
            StatusMessage = "Run conflict detection before exporting.";
            return;
        }

        if (choice is not ("PDF" or "Excel"))
            return;

        var page = Application.Current!.Windows[0].Page!;
        string path;
        try
        {
            var extension = choice == "Excel" ? "xlsx" : "pdf";
            var exportFolder = GetExportFolder();
            Directory.CreateDirectory(exportFolder);
            var fileName = $"conflict-report-{DateTime.Now:yyyyMMdd-HHmmss}.{extension}";
            path = Path.Combine(exportFolder, fileName);
            var requirements = _repository.GetAll();
            var conflicts = _repository.GetConflicts();

            IsBusy = true;
            StatusMessage = $"Exporting {choice} report…";
            if (choice == "Excel")
                await Task.Run(() => _exporter.ExportExcelAsync(requirements, conflicts, path));
            else
                await Task.Run(() => _exporter.ExportPdfAsync(requirements, conflicts, path));
        }
        catch (Exception ex)
        {
            StatusMessage = "Export failed: " + ex.Message;
            return;
        }
        finally
        {
            IsBusy = false;
        }

        StatusMessage = $"Saved {choice} report to {path}";
        var open = await page.DisplayAlertAsync(
            "Export complete",
            $"Your {choice} report was saved as {Path.GetFileName(path)}. Would you like to open it now?",
            "Open",
            "Cancel");
        if (!open)
            return;

        try
        {
            await Launcher.Default.OpenAsync(new OpenFileRequest("Open report", new ReadOnlyFile(path)));
        }
        catch (Exception ex)
        {
            StatusMessage = "Could not open the report: " + ex.Message;
        }
    }

    // Android: app-specific Downloads folder, writable without storage permissions.
    // iOS and Mac Catalyst: the sandboxed app data folder; the public Downloads folder is not writable.
    // Windows: the user's Downloads folder.
    private static string GetExportFolder()
    {
#if ANDROID
        var androidFolder = Android.App.Application.Context
            .GetExternalFilesDir(Android.OS.Environment.DirectoryDownloads)?.AbsolutePath;
        return !string.IsNullOrWhiteSpace(androidFolder) ? androidFolder : FileSystem.AppDataDirectory;
#elif IOS || MACCATALYST
        return FileSystem.AppDataDirectory;
#else
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
#endif
    }
}
