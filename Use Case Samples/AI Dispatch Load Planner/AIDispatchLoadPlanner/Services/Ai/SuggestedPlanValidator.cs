using System.Text.Json;
using AIDispatchLoadPlanner.Models;

namespace AIDispatchLoadPlanner.Services.Ai;

public sealed record AlternativeSuggestion(string PackageId, IReadOnlyList<string> VehicleIds, string Reason);

/// <summary>A response that C# has fully validated. Assignments are suggestions until the dispatcher accepts them.</summary>
public sealed record SuggestedPlan(
    IReadOnlyList<ShipmentAssignment> Assignments,
    IReadOnlyList<AlternativeSuggestion> Alternatives,
    string Summary);

/// <summary>Strict, pure validation of AI output against the <see cref="PlanningRequest"/> that produced it.</summary>
public sealed class SuggestedPlanValidator
{
    public const int MaxTextLength = 160;
    public const int MaxSummaryLength = 400;
    public const int MaxExplanationLength = 300;

    public AiResult<SuggestedPlan> Validate(PlanningRequest request, string? json)
    {
        if (!TryParse(json, out var root, out var parseError))
            return AiResult<SuggestedPlan>.Invalid(InvalidReason.MalformedJson, parseError);

        using (root)
        {
            var rootEl = root!.RootElement;
            if (rootEl.ValueKind != JsonValueKind.Object ||
                !rootEl.TryGetProperty("assignments", out var list) || list.ValueKind != JsonValueKind.Array)
                return Invalid(InvalidReason.SchemaViolation, "Response is missing the \"assignments\" array.");

            var packages = request.Packages.ToDictionary(p => p.Id);
            var vehicleIds = request.Vehicles.Select(v => v.Id).ToHashSet();
            var deferred = request.Deferred.ToHashSet();
            var seen = new HashSet<string>();
            var assignments = new List<ShipmentAssignment>();

            foreach (var item in list.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object ||
                    !TryString(item, "packageId", out var packageId) ||
                    !TryString(item, "vehicleId", out var vehicleId) ||
                    !item.TryGetProperty("stopSequence", out var seqEl) ||
                    seqEl.ValueKind != JsonValueKind.Number || !seqEl.TryGetInt32(out var sequence))
                    return Invalid(InvalidReason.SchemaViolation, "An assignment is missing packageId, vehicleId or an integer stopSequence.");

                if (deferred.Contains(packageId))
                    return Invalid(InvalidReason.DeferredPackageAssigned, $"{packageId} is deferred by the dispatcher and cannot be assigned.");
                if (!packages.TryGetValue(packageId, out var package))
                    return Invalid(InvalidReason.UnknownPackage, $"Unknown package {packageId}.");
                if (!seen.Add(packageId))
                    return Invalid(InvalidReason.DuplicatePackage, $"{packageId} is assigned more than once.");
                if (!vehicleIds.Contains(vehicleId))
                    return Invalid(InvalidReason.UnknownVehicle, $"Unknown vehicle {vehicleId}.");
                if (!package.AllowedVehicleIds.Contains(vehicleId))
                    return Invalid(InvalidReason.IneligibleVehicle, $"{vehicleId} is not an approved vehicle for {packageId}.");

                var consideration = item.TryGetProperty("consideration", out var cEl) && cEl.ValueKind == JsonValueKind.String
                    ? TextSanitizer.Clean(cEl.GetString()) : "";
                if (consideration.Length > MaxTextLength)
                    return Invalid(InvalidReason.TextTooLong, $"The consideration for {packageId} is too long.");

                assignments.Add(new ShipmentAssignment
                {
                    PackageId = packageId,
                    VehicleId = vehicleId,
                    StopSequence = sequence,
                    Status = AssignmentStatus.Assigned,
                    Origin = AssignmentOrigin.AiSuggested,
                    ConsiderationText = consideration.Length == 0 ? null : consideration
                });
            }

            var missing = packages.Keys.FirstOrDefault(id => !seen.Contains(id));
            if (missing is not null)
                return Invalid(InvalidReason.MissingPackage, $"{missing} was not assigned.");

            foreach (var group in assignments.GroupBy(a => a.VehicleId))
            {
                var ordered = group.Select(a => a.StopSequence).OrderBy(s => s).ToList();
                if (!ordered.SequenceEqual(Enumerable.Range(1, ordered.Count)))
                    return Invalid(InvalidReason.NonContiguousSequence, $"Stop sequence for {group.Key} is not contiguous from 1.");
            }

            foreach (var pin in request.Pinned)
            {
                var match = assignments.FirstOrDefault(a => a.PackageId == pin.PackageId);
                if (match is null || match.VehicleId != pin.VehicleId || match.StopSequence != pin.StopSequence)
                    return Invalid(InvalidReason.PinnedChanged, $"The dispatcher-fixed assignment for {pin.PackageId} was changed.");
            }

            var alternatives = new List<AlternativeSuggestion>();
            if (rootEl.TryGetProperty("alternatives", out var altList) && altList.ValueKind == JsonValueKind.Array)
            {
                foreach (var alt in altList.EnumerateArray())
                {
                    // Alternatives are advisory and filtered, never trusted: drop anything not C#-approved.
                    if (alt.ValueKind != JsonValueKind.Object || !TryString(alt, "packageId", out var altPackage) ||
                        !packages.TryGetValue(altPackage, out var altPkg) ||
                        !alt.TryGetProperty("vehicleIds", out var ids) || ids.ValueKind != JsonValueKind.Array)
                        continue;

                    var allowed = ids.EnumerateArray()
                        .Where(e => e.ValueKind == JsonValueKind.String)
                        .Select(e => e.GetString()!)
                        .Where(id => altPkg.AllowedVehicleIds.Contains(id))
                        .Distinct().ToList();
                    if (allowed.Count == 0) continue;

                    var reason = alt.TryGetProperty("reason", out var rEl) && rEl.ValueKind == JsonValueKind.String
                        ? TextSanitizer.Clean(rEl.GetString()) : "";
                    if (reason.Length > MaxTextLength)
                        return Invalid(InvalidReason.TextTooLong, $"The reason for an alternative on {altPackage} is too long.");
                    alternatives.Add(new AlternativeSuggestion(altPackage, allowed, reason));
                }
            }

            var summary = rootEl.TryGetProperty("summary", out var sEl) && sEl.ValueKind == JsonValueKind.String
                ? TextSanitizer.Clean(sEl.GetString()) : "";
            if (summary.Length > MaxSummaryLength)
                return Invalid(InvalidReason.TextTooLong, "The summary is too long.");

            return AiResult<SuggestedPlan>.Success(new SuggestedPlan(assignments, alternatives, summary));
        }
    }

    /// <summary>Validates an explanation response: <c>{"explanation": "..."}</c>.</summary>
    public AiResult<string> ValidateExplanation(string? json)
    {
        if (!TryParse(json, out var root, out var error))
            return AiResult<string>.Invalid(InvalidReason.MalformedJson, error);
        using (root)
        {
            if (root!.RootElement.ValueKind != JsonValueKind.Object ||
                !TryString(root.RootElement, "explanation", out var raw))
                return AiResult<string>.Invalid(InvalidReason.SchemaViolation, "Response is missing \"explanation\".");
            var text = TextSanitizer.Clean(raw);
            return text.Length > MaxExplanationLength
                ? AiResult<string>.Invalid(InvalidReason.TextTooLong, "The explanation is too long.")
                : AiResult<string>.Success(text);
        }
    }

    private static AiResult<SuggestedPlan> Invalid(InvalidReason reason, string message) =>
        AiResult<SuggestedPlan>.Invalid(reason, message);

    private static bool TryString(JsonElement obj, string name, out string value)
    {
        value = "";
        if (!obj.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String) return false;
        value = el.GetString()!.Trim();
        return value.Length > 0;
    }

    private static bool TryParse(string? json, out JsonDocument? doc, out string error)
    {
        doc = null;
        error = "";
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "The response was empty.";
            return false;
        }
        try
        {
            doc = JsonDocument.Parse(StripFences(json));
            return true;
        }
        catch (JsonException)
        {
            error = "The response was not valid JSON.";
            return false;
        }
    }

    private static string StripFences(string text)
    {
        var t = text.Trim();
        if (!t.StartsWith("```", StringComparison.Ordinal)) return t;
        var firstNewline = t.IndexOf('\n');
        if (firstNewline < 0) return t;
        t = t[(firstNewline + 1)..];
        var end = t.LastIndexOf("```", StringComparison.Ordinal);
        return (end >= 0 ? t[..end] : t).Trim();
    }
}
