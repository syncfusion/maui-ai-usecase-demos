using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using Syncfusion.Maui.DataGrid;
using Syncfusion.Maui.DataGrid.Exporting;
using Syncfusion.Pdf;

namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Exports the approved manifest through SfDataGrid's export controllers, honouring the grid's grouping, and hands
/// the file to the platform. The full desktop grid is always the source, so mobile exports every column too.
/// Failures return a <see cref="Result{T}"/> and never change the page.
/// </summary>
public sealed class ManifestExportService : IManifestExporter
{
    private const string ExcelMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private SfDataGrid? _grid;

    /// <summary>The page registers its (full-column) grid once it is created.</summary>
    public void AttachGrid(SfDataGrid grid) => _grid = grid;

    public Task<Result<string>> ExportExcelAsync(CancellationToken cancellationToken = default) =>
        RunAsync("xlsx", ExcelMime, "Open the manifest workbook", stream =>
        {
            var controller = new DataGridExcelExportingController();
            var option = new DataGridExcelExportingOption
            {
                CanExportGroups = true,
                CanExportHeader = true,
                CanExportColumnWidth = true,
                CanApplyGridStyle = true,
                CanAllowOutlining = true
            };
            using var engine = controller.ExportToExcel(_grid!, option);
            var workbook = engine.Excel.Workbooks[0];
            workbook.SaveAs(stream);
            workbook.Close();
        });

    public Task<Result<string>> PrintAsync(CancellationToken cancellationToken = default) =>
        RunAsync("pdf", "application/pdf", "Print or share the manifest", stream =>
        {
            var controller = new DataGridPdfExportingController();
            var option = new DataGridPdfExportingOption
            {
                CanExportGroups = true,
                CanExportHeader = true,
                CanRepeatHeaders = true,
                CanExportColumnWidth = true,
                CanFitAllColumnsInOnePage = true,
                CanApplyGridStyle = true
            };
            PdfDocument document = controller.ExportToPdf(_grid!, option);
            document.Save(stream);
            document.Close(true);
        });

    private async Task<Result<string>> RunAsync(string extension, string mimeType, string title, Action<Stream> write)
    {
        if (_grid is null) return Result<string>.Failure("The manifest grid is not ready yet.");

        try
        {
            var fileName = $"AI-Dispatch-Manifest-{DateTime.Now:yyyyMMdd-HHmmss}.{extension}";
            var path = Path.Combine(FileSystem.CacheDirectory, fileName);

            // The grid's data view belongs to the UI thread.
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                using var stream = new MemoryStream();
                write(stream);
                File.WriteAllBytes(path, stream.ToArray());
            });

            await MainThread.InvokeOnMainThreadAsync(() => Hand(path, mimeType, title));
            return Result<string>.Success(fileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                        or InvalidOperationException or FeatureNotSupportedException or PermissionException)
        {
            return Result<string>.Failure(ex.Message);
        }
    }

    private static Task Hand(string path, string mimeType, string title)
    {
        // Windows has no share sheet for files: open the file so the user can save or print from its viewer.
        if (DeviceInfo.Platform == DevicePlatform.WinUI)
            return Launcher.Default.OpenAsync(new OpenFileRequest(title, new ReadOnlyFile(path, mimeType)));

        return Share.Default.RequestAsync(new ShareFileRequest(title, new ShareFile(path, mimeType)));
    }
}
