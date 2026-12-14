using System.Text;
using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Sessions;

namespace CodeInvestigationAssistant.Application.Features.Reports;

internal sealed class ExportReportHandler : IExportReportHandler
{
    #region Member Variables

    /// <summary>Represents the <see cref="ISessionStore"/> that owns session state.</summary>
    private readonly ISessionStore _sessions;

    #endregion

    #region Constructors

    /// <param name="sessions">The <see cref="ISessionStore"/> that represents the investigation store.</param>
    public ExportReportHandler(ISessionStore sessions)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    }

    #endregion

    #region Export Methods

    /// <summary>Represents the method that produces a literal Markdown report from authorized accepted results.</summary>
    public byte[] Export(string owner, Guid sessionId, Guid snapshotId)
    {
        var state = _sessions.Access(owner, sessionId, true, session =>
            (session.Reports.GetValueOrDefault(snapshotId)?.ToArray() ?? [], session.Outcomes.GetValueOrDefault(snapshotId)));
        if (state.Item1.Length == 0)
            throw new InvestigationException("No validated report is available for this snapshot.");

        var output = new StringBuilder("# Code investigation report\n\n");
        output.AppendLine($"Latest run status: {state.Item2?.Status ?? "succeeded"}");
        foreach (var report in state.Item1)
            AppendReport(output, report);
        if (state.Item2 is { Status: not "succeeded" } update)
        {
            output.AppendLine("\n## Latest run activity");
            AppendActivity(output, update.Activity);
        }

        var bytes = Encoding.UTF8.GetBytes(output.ToString());
        if (bytes.Length > InvestigationLimits.SessionReportBytes)
            throw new InvestigationException("The report exceeds the download size limit.");
        return bytes;
    }

    /// <summary>Represents the method that writes one accepted run and its supporting evidence.</summary>
    private static void AppendReport(StringBuilder output, RunReport report)
    {
        output.AppendLine(report.Question is null ? "\n## Initial analysis" : "\n## Follow-up");
        output.AppendLine($"Standards version: {report.StandardsVersion}  ");
        output.AppendLine($"Status: {report.Status}  ");
        output.AppendLine($"Snapshot: {report.SnapshotId}");
        if (report.Question is not null)
            AppendLiteral(output, report.Question);

        output.AppendLine("\n### Snapshot scope");
        foreach (var file in report.Files)
            AppendLiteral(output, file);

        output.AppendLine("\n### Analysis");
        foreach (var claim in report.Claims)
        {
            output.AppendLine($"\n**{claim.Topic} · {claim.Kind}** {claim.EvidenceId}");
            AppendLiteral(output, claim.Text);
        }
        output.AppendLine("\n### Findings");
        foreach (var finding in report.Findings)
        {
            output.AppendLine($"\n**{finding.RuleId} · {finding.Obligation} · {finding.Classification} · {finding.Severity}**");
            output.AppendLine($"Evidence: {finding.Evidence.Id}");
            AppendLiteral(output, $"Impact: {finding.Impact}\nRecommendation: {finding.Recommendation}" +
                (finding.MissingContext is null ? "" : $"\nMissing context: {finding.MissingContext}"));
        }
        output.AppendLine("\n### Evidence");
        foreach (var evidence in report.Evidence)
            AppendLiteral(output, $"{evidence.Id} · {evidence.Path}:{evidence.Start}-{evidence.End}\n{evidence.Excerpt}");
        output.AppendLine("\n### Limitations");
        foreach (var limitation in report.Limitations)
            AppendLiteral(output, limitation);
        output.AppendLine("\n### Tool activity");
        AppendActivity(output, report.Activity);
    }

    /// <summary>Represents the method that writes actual operations without interpreting source-derived text.</summary>
    private static void AppendActivity(StringBuilder output, IReadOnlyList<ToolActivity> activity)
    {
        foreach (var item in activity)
            AppendLiteral(output, $"{item.Tool} · {item.Status} · {item.Scope}{(item.Truncated ? " · limited" : "")}");
    }

    /// <summary>Represents the method that writes text in a literal Markdown code block.</summary>
    private static void AppendLiteral(StringBuilder output, string value)
    {
        output.AppendLine();
        foreach (var line in value.ReplaceLineEndings("\n").Split('\n'))
            output.Append("    ").AppendLine(line);
        output.AppendLine();
    }

    #endregion
}
