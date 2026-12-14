using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services;

/// <summary>
/// Writes the approved manifest to a file and hands it to the platform. The app implements this on top of
/// SfDataGrid's export; tests use a fake. A failure must leave the page untouched.
/// </summary>
public interface IManifestExporter
{
    /// <summary>Exports an XLSX workbook. On success the value is the file name.</summary>
    Task<Result<string>> ExportExcelAsync(CancellationToken cancellationToken = default);

    /// <summary>Renders a PDF and sends it to the platform print or share target. On success the value is the file name.</summary>
    Task<Result<string>> PrintAsync(CancellationToken cancellationToken = default);
}
