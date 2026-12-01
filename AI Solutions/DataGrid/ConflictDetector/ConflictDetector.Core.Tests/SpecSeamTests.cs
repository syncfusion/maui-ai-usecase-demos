using System.Text;
using ConflictDetector.Services;
using Xunit;

namespace ConflictDetector.Core.Tests;

public class SpecSeamTests
{
    [Fact]
    public void Csv_import_skips_blank_and_duplicate_ids_and_ignores_extra_columns()
    {
        var csv = """
            Requirement ID,Notes,Requirement Text
            R001,ignore,Guest users can access reports.
            ,skip,Missing id
            R002,,
            R001,dup,Authentication is required for all reports.
            R015,keep,Authentication is required for all reports.

            """;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = new RequirementImporter().Import(stream, "requirements.csv");

        Assert.Equal(2, result.AcceptedRows);
        Assert.Equal(3, result.SkippedRows);
        Assert.Equal("R001", result.Requirements[0].Id);
        Assert.Equal("Guest users can access reports.", result.Requirements[0].RequirementText);
        Assert.Equal("R015", result.Requirements[1].Id);
    }

    [Fact]
    public void Missing_required_column_is_rejected()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Name,Text\nA,B\n"));
        var error = Assert.Throws<InvalidOperationException>(() => new RequirementImporter().Import(stream, "bad.csv"));
        Assert.Contains("Requirement ID", error.Message);
    }

    [Fact]
    public void ReplaceAll_clears_prior_conflicts()
    {
        var repository = new InMemoryRequirementRepository();
        repository.ReplaceAll(SampleRequirements.Build());
        repository.ReplaceConflicts(
        [
            new Models.ConflictResult
            {
                RequirementId = "R001",
                ConflictingRequirementId = "R015",
                Status = "Conflict",
                Explanation = "Authentication contradiction"
            }
        ]);

        repository.ReplaceAll([new Models.Requirement { Id = "R9", RequirementText = "Only one." }]);

        Assert.Empty(repository.GetConflicts());
        Assert.Equal(1, repository.Count());
        Assert.Equal("R9", repository.GetById("R9")!.Id);
    }

    [Fact]
    public void Normalizer_drops_unknown_ids_collapses_duplicates_and_keeps_multiple_pairs()
    {
        var json = """
            {
              "conflicts": [
                {"requirementA":"R001","requirementB":"R015","status":"Conflict","explanation":"Authentication contradiction","suggestedResolution":"Require sign-in."},
                {"requirementA":"R015","requirementB":"R001","status":"Conflict","explanation":"Same pair","suggestedResolution":"Ignore"},
                {"requirementA":"R001","requirementB":"R028","status":"Conflict","explanation":"Retention violation","suggestedResolution":"Keep records."},
                {"requirementA":"R999","requirementB":"R001","status":"Conflict","explanation":"Unknown","suggestedResolution":"Drop"}
              ]
            }
            """;

        var pairs = ConflictResultNormalizer.Parse(json, ["R001", "R015", "R028"]);

        Assert.Equal(2, pairs.Count);
        Assert.Contains(pairs, p => p.RequirementId == "R001" && p.ConflictingRequirementId == "R015");
        Assert.Contains(pairs, p => p.ConflictingRequirementId == "R028");
        Assert.All(pairs, p => Assert.Equal("Conflict", p.Status));
    }

    [Fact]
    public void Empty_json_list_is_success_and_non_json_is_failure()
    {
        var empty = ConflictResultNormalizer.Parse("""{"conflicts":[]}""", ["R001"]);
        Assert.Empty(empty);
        Assert.Throws<InvalidOperationException>(() => ConflictResultNormalizer.Parse("not json", ["R001"]));
    }

    [Fact]
    public void Prompt_includes_every_requirement_and_forbids_out_of_scope_tasks()
    {
        var sample = SampleRequirements.Build();
        var prompt = ConflictPromptBuilder.SystemPrompt + ConflictPromptBuilder.BuildUserMessage(sample);

        Assert.Contains("Do not identify duplicates", prompt);
        Assert.Contains("structured JSON", prompt);
        Assert.Contains("R001: Guest users can access reports.", prompt);
        Assert.Contains("R041: Reports must be watermarked before export.", prompt);
        Assert.Equal(sample.Count, prompt.Split('\n').Count(line => line.StartsWith("R", StringComparison.Ordinal) && line.Contains(':')));
    }

    [Fact]
    public void Sample_size_and_required_sentences()
    {
        var sample = SampleRequirements.Build();
        Assert.InRange(sample.Count, 50, 100);
        Assert.Contains(sample, r => r.RequirementText == "Guest users can access reports.");
        Assert.Contains(sample, r => r.RequirementText == "Authentication is required for all reports.");
        Assert.Contains(sample, r => r.RequirementText == "Users can permanently delete records.");
        Assert.Contains(sample, r => r.RequirementText == "Records must be retained for seven years.");
        Assert.Contains(sample, r => r.RequirementText == "Passwordless authentication is mandatory.");
        Assert.Contains(sample, r => r.RequirementText == "Username and password authentication is required.");
        Assert.Contains(sample, r => r.RequirementText == "Users can export reports to PDF.");
        Assert.Contains(sample, r => r.RequirementText == "Reports must be watermarked before export.");
    }

    [Fact]
    public async Task Excel_export_contains_every_pair()
    {
        var requirements = SampleRequirements.Build();
        var conflicts = new[]
        {
            new Models.ConflictResult
            {
                RequirementId = "R001",
                ConflictingRequirementId = "R015",
                Status = "Conflict",
                Explanation = "Authentication contradiction",
                SuggestedResolution = "Require authentication."
            }
        };

        var path = Path.Combine(Path.GetTempPath(), $"conflicts-{Guid.NewGuid():N}.xlsx");
        await new ConflictReportExporter().ExportExcelAsync(requirements, conflicts, path);
        Assert.True(new FileInfo(path).Length > 0);

        using var stream = File.OpenRead(path);
        using var engine = new Syncfusion.XlsIO.ExcelEngine();
        var sheet = engine.Excel.Workbooks.Open(stream).Worksheets[0];
        Assert.Equal("R001", sheet.Range[2, 1].Text);
        Assert.Equal("Guest users can access reports.", sheet.Range[2, 2].Text);
        Assert.Equal("R015", sheet.Range[2, 3].Text);
        Assert.Contains("Authentication", sheet.Range[2, 6].Text);
        File.Delete(path);
    }
}
