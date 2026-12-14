using System.Text;
using System.Text.Json;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Uploads;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed class SnapshotToolDispatcher
{
    #region Tool Methods

    /// <summary>Represents the method that dispatches a permitted tool against the bound snapshot.</summary>
    public ToolResult Execute(SourceSnapshot snapshot, ToolRequest request, List<Evidence> accepted, ToolContinuationState continuations, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var document = JsonDocument.Parse(request.Arguments, new JsonDocumentOptions { MaxDepth = 4 });
            var args = document.RootElement;
            return request.Name switch
            {
                "list" => List(snapshot, args, continuations),
                "search" => Search(snapshot, args, accepted, continuations, cancellationToken),
                "read" => Read(snapshot, args, accepted),
                _ => Denied("unknown")
            };
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return Denied(request.Name is "list" or "search" or "read" ? request.Name : "unknown");
        }
    }

    /// <summary>Represents the method that lists a bounded page of logical paths.</summary>
    private static ToolResult List(SourceSnapshot snapshot, JsonElement args, ToolContinuationState continuations)
    {
        var offset = Offset(args, continuations, "list", null);
        if (offset > snapshot.Files.Count)
            return Denied("list");
        var result = snapshot.Files.Keys.Skip(offset).Take(100).ToList();
        while (JsonSerializer.SerializeToUtf8Bytes(result).Length > InvestigationLimits.ToolBytes - 256)
            result.RemoveAt(result.Count - 1);
        var next = offset + result.Count;
        var limited = next < snapshot.Files.Count;
        return new ToolResult(new { paths = result, continuation = limited ? (Guid?)continuations.Issue("list", null, next) : null }, [],
            new ToolActivity("list", "succeeded", "Uploaded paths", limited));
    }

    /// <summary>Represents the method that searches source lines for a literal string.</summary>
    private static ToolResult Search(SourceSnapshot snapshot, JsonElement args, List<Evidence> accepted,
        ToolContinuationState continuations, CancellationToken cancellationToken)
    {
        var query = args.GetProperty("query").GetString();
        if (string.IsNullOrWhiteSpace(query) || query.Length > 256)
            return Denied("search");
        var offset = Offset(args, continuations, "search", query);
        var matches = new List<Evidence>();
        var seen = 0;
        foreach (var file in snapshot.Files.Values)
        {
            for (var index = 0; index < file.Lines.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!file.Lines[index].Contains(query, StringComparison.OrdinalIgnoreCase) || seen++ < offset)
                    continue;

                // Read the full range explicitly if a search hit cannot fit in a tool result.
                var line = file.Lines[index];
                var evidenceId = line.Length > 1000 ? string.Empty : $"E{accepted.Count + matches.Count(match => match.Excerpt.Length > 0) + 1}";
                var item = new Evidence(evidenceId, file.Path, index + 1, index + 1, line.Length > 1000 ? string.Empty : line);
                matches.Add(item);
                if (matches.Count > 50 || JsonSerializer.SerializeToUtf8Bytes(matches).Length > InvestigationLimits.ToolBytes - 256)
                {
                    matches.RemoveAt(matches.Count - 1);
                    return SearchResult(matches, continuations.Issue("search", query, offset + matches.Count));
                }
            }
        }
        return SearchResult(matches, null);
    }

    /// <summary>Represents the method that formats a scoped search page.</summary>
    private static ToolResult SearchResult(List<Evidence> matches, Guid? next) =>
        new(new { matches, continuation = next }, matches.Where(match => match.Excerpt.Length > 0).ToArray(),
            new ToolActivity("search", "succeeded", "Uploaded source", next.HasValue || matches.Any(match => match.Excerpt.Length == 0)));

    /// <summary>Represents the method that reads one inclusive range from a source file.</summary>
    private static ToolResult Read(SourceSnapshot snapshot, JsonElement args, List<Evidence> accepted)
    {
        var path = args.GetProperty("path").GetString();
        var start = args.GetProperty("start").GetInt32();
        var end = args.GetProperty("end").GetInt32();
        if (path is null || !snapshot.Files.TryGetValue(path, out var source) ||
            start < 1 || end < start || end > source.Lines.Length || end - start >= 150)
            return Denied("read");

        var excerpt = string.Join('\n', source.Lines[(start - 1)..end]);
        var evidence = new Evidence($"E{accepted.Count + 1}", source.Path, start, end, excerpt);
        if (Encoding.UTF8.GetByteCount(excerpt) > InvestigationLimits.ToolBytes - 256 ||
            JsonSerializer.SerializeToUtf8Bytes(evidence).Length > InvestigationLimits.ToolBytes)
            return new ToolResult(new { error = "Range exceeds the result budget; request fewer lines." }, [],
                new ToolActivity("read", "limited", $"{source.Path}:{start}-{end}", true));

        return new ToolResult(evidence, [evidence], new ToolActivity("read", "succeeded", $"{source.Path}:{start}-{end}", false));
    }

    /// <summary>Represents the method that reads a page offset within the current request.</summary>
    private static int Offset(JsonElement args, ToolContinuationState continuations, string tool, string? query) =>
        args.TryGetProperty("continuation", out var value) ? continuations.Resolve(value.GetGuid(), tool, query) : 0;

    /// <summary>Represents the method that returns an evidence-free rejection.</summary>
    private static ToolResult Denied(string operation) =>
        new(new { error = "Invalid or unavailable tool request." }, [], new ToolActivity(operation, "denied", "Current snapshot", false));

    #endregion
}
