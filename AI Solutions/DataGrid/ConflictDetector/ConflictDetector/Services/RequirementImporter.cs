using System.Globalization;
using System.Text;
using ConflictDetector.Models;
using CsvHelper;
using CsvHelper.Configuration;
using Syncfusion.XlsIO;

namespace ConflictDetector.Services;

public sealed class RequirementImporter
{
    public ImportResult Import(Stream stream, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".csv" => ImportCsv(stream),
            ".xlsx" => ImportXlsx(stream),
            _ => throw new InvalidOperationException("Only Excel (.xlsx) and CSV files are accepted.")
        };
    }

    public ImportResult ImportCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null,
            PrepareHeaderForMatch = args => args.Header.Trim()
        };

        using var csv = new CsvReader(reader, config);
        if (!csv.Read() || !csv.ReadHeader())
            throw new InvalidOperationException("The file has no header row. Required columns: Requirement ID, Requirement Text.");

        var headers = csv.HeaderRecord ?? Array.Empty<string>();
        var idIndex = FindColumn(headers, "Requirement ID");
        var textIndex = FindColumn(headers, "Requirement Text");
        if (idIndex < 0 || textIndex < 0)
            throw new InvalidOperationException("The file must contain columns Requirement ID and Requirement Text.");

        var rows = new List<string[]>();
        while (csv.Read())
        {
            var record = new string[headers.Length];
            for (var i = 0; i < headers.Length; i++)
                record[i] = csv.GetField(i) ?? string.Empty;
            rows.Add(record);
        }

        return Build(rows, idIndex, textIndex);
    }

    public ImportResult ImportXlsx(Stream stream)
    {
        using var excel = new ExcelEngine();
        var application = excel.Excel;
        application.DefaultVersion = ExcelVersion.Xlsx;
        var workbook = application.Workbooks.Open(stream);
        var sheet = workbook.Worksheets[0];
        var used = sheet.UsedRange;
        if (used.LastRow < 1)
            throw new InvalidOperationException("The workbook is empty. Required columns: Requirement ID, Requirement Text.");

        var columnCount = used.LastColumn;
        var headers = new string[columnCount];
        for (var c = 1; c <= columnCount; c++)
            headers[c - 1] = used[1, c].DisplayText?.Trim() ?? string.Empty;

        var idIndex = FindColumn(headers, "Requirement ID");
        var textIndex = FindColumn(headers, "Requirement Text");
        if (idIndex < 0 || textIndex < 0)
            throw new InvalidOperationException("The file must contain columns Requirement ID and Requirement Text.");

        var rows = new List<string[]>();
        for (var r = 2; r <= used.LastRow; r++)
        {
            var record = new string[columnCount];
            for (var c = 1; c <= columnCount; c++)
                record[c - 1] = used[r, c].DisplayText ?? string.Empty;
            rows.Add(record);
        }

        workbook.Close();
        return Build(rows, idIndex, textIndex);
    }

    public static ImportResult Build(IEnumerable<string[]> rows, int idIndex, int textIndex)
    {
        var accepted = new List<Requirement>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skipped = 0;

        foreach (var row in rows)
        {
            var id = idIndex < row.Length ? row[idIndex].Trim() : string.Empty;
            var text = textIndex < row.Length ? row[textIndex].Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(text))
            {
                skipped++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text) || !seen.Add(id))
            {
                skipped++;
                continue;
            }

            accepted.Add(new Requirement { Id = id, RequirementText = text });
        }

        return new ImportResult { Requirements = accepted, SkippedRows = skipped };
    }

    public static int FindColumn(IReadOnlyList<string> headers, string expected)
    {
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i].Trim(), expected, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }
}
