using System.Text.Json;
using ConflictDetector.Models;

namespace ConflictDetector.Services;

public static class ConflictResultNormalizer
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static IReadOnlyList<ConflictResult> Parse(string json, IReadOnlyCollection<string> knownIds)
    {
        JsonElement envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<JsonElement>(json, JsonOpts);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("The model response was not valid JSON.", ex);
        }

        if (envelope.ValueKind != JsonValueKind.Object ||
            !envelope.TryGetProperty("conflicts", out var conflicts) ||
            conflicts.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("The model response did not contain a JSON conflicts array.");
        }

        var known = new HashSet<string>(knownIds, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var results = new List<ConflictResult>();

        foreach (var entry in conflicts.EnumerateArray())
        {
            var a = ReadString(entry, "requirementA");
            var b = ReadString(entry, "requirementB");
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
                continue;
            if (!known.Contains(a) || !known.Contains(b) || string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                continue;

            var key = PairKey(a, b);
            if (!seen.Add(key))
                continue;

            results.Add(new ConflictResult
            {
                RequirementId = a,
                ConflictingRequirementId = b,
                Status = "Conflict",
                Explanation = ReadString(entry, "explanation"),
                SuggestedResolution = ReadString(entry, "suggestedResolution")
            });
        }

        return results;
    }

    private static string ReadString(JsonElement entry, string name)
    {
        if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty(name, out var value))
            return string.Empty;
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
    }

    public static string PairKey(string a, string b)
    {
        var left = a.Trim();
        var right = b.Trim();
        return string.Compare(left, right, StringComparison.OrdinalIgnoreCase) <= 0
            ? $"{left}|{right}"
            : $"{right}|{left}";
    }
}
