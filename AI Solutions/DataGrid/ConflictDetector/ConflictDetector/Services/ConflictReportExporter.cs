using ConflictDetector.Models;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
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
        var font = new PdfStandardFont(PdfFontFamily.Helvetica, 11);
        var bold = new PdfStandardFont(PdfFontFamily.Helvetica, 12, PdfFontStyle.Bold);
        var page = document.Pages.Add();
        var y = 20f;
        page.Graphics.DrawString("Requirement conflict report", bold, PdfBrushes.Black, new Syncfusion.Drawing.PointF(20, y));
        y += 28;

        if (conflicts.Count == 0)
        {
            page.Graphics.DrawString("No conflicts.", font, PdfBrushes.Black, new Syncfusion.Drawing.PointF(20, y));
        }

        foreach (var conflict in conflicts)
        {
            var block = FormatPair(requirements, conflict);
            if (y > page.Size.Height - 120)
            {
                page = document.Pages.Add();
                y = 20;
            }

            page.Graphics.DrawString(block, font, PdfBrushes.Black, new Syncfusion.Drawing.RectangleF(20, y, page.Size.Width - 40, 100));
            y += 96;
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
            var a = requirements.FirstOrDefault(r => string.Equals(r.Id, conflict.RequirementId, StringComparison.OrdinalIgnoreCase));
            var b = requirements.FirstOrDefault(r => string.Equals(r.Id, conflict.ConflictingRequirementId, StringComparison.OrdinalIgnoreCase));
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

    public static string FormatPair(IReadOnlyList<Requirement> requirements, ConflictResult conflict)
    {
        var a = requirements.FirstOrDefault(r => string.Equals(r.Id, conflict.RequirementId, StringComparison.OrdinalIgnoreCase));
        var b = requirements.FirstOrDefault(r => string.Equals(r.Id, conflict.ConflictingRequirementId, StringComparison.OrdinalIgnoreCase));
        return $"{conflict.RequirementId}: {a?.RequirementText}\n{conflict.ConflictingRequirementId}: {b?.RequirementText}\n{conflict.Explanation}\n{conflict.SuggestedResolution}";
    }
}
