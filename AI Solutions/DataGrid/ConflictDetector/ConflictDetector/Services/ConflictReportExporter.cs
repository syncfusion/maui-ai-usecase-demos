using ConflictDetector.Models;
using Syncfusion.Drawing;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Pdf.Grid;
using Syncfusion.XlsIO;

namespace ConflictDetector.Services;

public interface IConflictReportExporter
{
    Task ExportExcelAsync(
        IReadOnlyList<Requirement> requirements,
        IReadOnlyList<ConflictResult> conflicts,
        string destination);

    Task ExportPdfAsync(
        IReadOnlyList<Requirement> requirements,
        IReadOnlyList<ConflictResult> conflicts,
        string destination);
}

public sealed class ConflictReportExporter : IConflictReportExporter
{
    public Task ExportExcelAsync(
        IReadOnlyList<Requirement> requirements,
        IReadOnlyList<ConflictResult> conflicts,
        string destination)
    {
        using var engine = new ExcelEngine();
        var workbook = engine.Excel.Workbooks.Create(1);
        var sheet = workbook.Worksheets[0];
        sheet.Name = "Conflicts";
        WriteConflicts(sheet, requirements, conflicts);
        using var stream = File.Create(destination);
        workbook.SaveAs(stream);
        workbook.Close();
        return Task.CompletedTask;
    }

    public Task ExportPdfAsync(
        IReadOnlyList<Requirement> requirements,
        IReadOnlyList<ConflictResult> conflicts,
        string destination)
    {
        using var document = new PdfDocument();
        var font = new PdfStandardFont(PdfFontFamily.Helvetica, 10);
        var bold = new PdfStandardFont(PdfFontFamily.Helvetica, 12, PdfFontStyle.Bold);
        var page = document.Pages.Add();
        page.Graphics.DrawString("Requirement conflict report", bold, PdfBrushes.Black, new Syncfusion.Drawing.PointF(20, 20));

        if (conflicts.Count == 0)
        {
            page.Graphics.DrawString("No conflicts.", font, PdfBrushes.Black, new Syncfusion.Drawing.PointF(20, 52));
        }
        else
        {
            var grid = new PdfGrid();
            grid.Columns.Add(4);
            grid.Style.Font = font;
            grid.Style.CellPadding = new PdfPaddings(5, 5, 5, 5);
            grid.AllowRowBreakAcrossPages = true;

            var header = grid.Headers.Add(1)[0];
            string[] headers = ["Requirement A", "Requirement B", "Explanation", "Suggested resolution"];
            for (var i = 0; i < headers.Length; i++)
            {
                header.Cells[i].Value = headers[i];
                header.Cells[i].Style.Font = bold;
            }

            foreach (var conflict in conflicts)
            {
                var a = FindRequirement(requirements, conflict.RequirementId);
                var b = FindRequirement(requirements, conflict.ConflictingRequirementId);
                var row = grid.Rows.Add();
                row.Cells[0].Value = $"{conflict.RequirementId}: {a?.RequirementText}";
                row.Cells[1].Value = $"{conflict.ConflictingRequirementId}: {b?.RequirementText}";
                row.Cells[2].Value = conflict.Explanation;
                row.Cells[3].Value = conflict.SuggestedResolution;
            }

            grid.Draw(page, new Syncfusion.Drawing.PointF(20, 52));
        }

        using var stream = File.Create(destination);
        document.Save(stream);
        document.Close(true);
        return Task.CompletedTask;
    }

    private static void WriteConflicts(IWorksheet sheet, IReadOnlyList<Requirement> requirements, IReadOnlyList<ConflictResult> conflicts)
    {
        string[] headers = ["Req A", "Req A Text", "Req B", "Req B Text", "Status", "Explanation", "Suggested Resolution"];
        for (var i = 0; i < headers.Length; i++)
            sheet.Range[1, i + 1].Text = headers[i];

        var row = 2;
        foreach (var conflict in conflicts)
        {
            var a = FindRequirement(requirements, conflict.RequirementId);
            var b = FindRequirement(requirements, conflict.ConflictingRequirementId);
            sheet.Range[row, 1].Text = conflict.RequirementId;
            sheet.Range[row, 2].Text = a?.RequirementText ?? string.Empty;
            sheet.Range[row, 3].Text = conflict.ConflictingRequirementId;
            sheet.Range[row, 4].Text = b?.RequirementText ?? string.Empty;
            sheet.Range[row, 5].Text = conflict.Status;
            sheet.Range[row, 6].Text = conflict.Explanation;
            sheet.Range[row, 7].Text = conflict.SuggestedResolution;
            row++;
        }
    }

    private static Requirement? FindRequirement(IReadOnlyList<Requirement> requirements, string id) =>
        requirements.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));
}
