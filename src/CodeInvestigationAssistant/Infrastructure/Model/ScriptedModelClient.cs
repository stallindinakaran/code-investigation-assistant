using System.Text.Json;
using CodeInvestigationAssistant.Application.Features.Investigations;

namespace CodeInvestigationAssistant.Infrastructure.Model;

internal sealed class ScriptedModelClient : IInvestigationModel
{
    public string Destination => "Local scripted fixture provider (no network transfer)";
    public bool IsPreview => true;

    #region Model Methods

    /// <summary>Represents the method that retrieves explicitly labeled fixture evidence for local validation.</summary>
    /// <param name="request">The <see cref="String"/> that represents the structured investigation request.</param>
    /// <param name="maxOutputTokens">The <see cref="Int32"/> that represents the reserved output budget.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/> that represents run cancellation.</param>
    /// <returns>The <see cref="Task{TResult}"/> that contains the next fixture tool request or result.</returns>
    public Task<ModelReply> RespondAsync(string request, int maxOutputTokens, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(request);
        var root = document.RootElement;
        var question = root.GetProperty("question").GetString();
        var turn = root.GetProperty("turn").GetInt32();
        if (turn == 0)
            return Task.FromResult(new ModelReply([new ToolRequest("list", "{}")], null, 16));
        if (turn == 1)
            return Task.FromResult(new ModelReply([new ToolRequest("search", """{"query":"Fixture "}""")], null, 24));

        var overviewQuestion = question is not null &&
            (question.Contains("about", StringComparison.OrdinalIgnoreCase) ||
             question.Contains("purpose", StringComparison.OrdinalIgnoreCase));
        var evidence = root.GetProperty("toolResults").EnumerateArray()
            .Select(result => result.GetProperty("payload"))
            .Where(payload => payload.TryGetProperty("matches", out _))
            .SelectMany(payload => payload.GetProperty("matches").EnumerateArray())
            .Select(item => (Excerpt: item.GetProperty("Excerpt").GetString()!, Id: item.GetProperty("Id").GetString()))
            .Select(item => (item.Excerpt, item.Id, Topic: Topic(item.Excerpt)))
            .Where(item => item.Topic is not null);
        if (question is not null)
            evidence = evidence.Where(item => overviewQuestion ? item.Topic == "purpose" :
                item.Excerpt.Contains(question, StringComparison.OrdinalIgnoreCase));

        var claims = evidence.Take(8).Select(item => new ReportClaim(question is null ? item.Topic! : "follow-up",
            "observation", item.Excerpt, item.Id)).ToArray();
        var final = JsonSerializer.Serialize(new CandidateReport(claims, []));
        return Task.FromResult(new ModelReply([], final, Math.Min(maxOutputTokens, final.Length)));
    }

    /// <summary>Represents the method that recognizes a fixture label at the start of a source line.</summary>
    private static string? Topic(string line)
    {
        var content = line.TrimStart();
        if (content.StartsWith("//", StringComparison.Ordinal))
            content = content[2..].TrimStart();
        else if (content.StartsWith('#'))
            content = content[1..].TrimStart();

        return new[] { "purpose", "flow", "business rules", "dependencies" }
            .FirstOrDefault(topic => content.StartsWith($"Fixture {topic}:", StringComparison.OrdinalIgnoreCase));
    }

    #endregion
}
