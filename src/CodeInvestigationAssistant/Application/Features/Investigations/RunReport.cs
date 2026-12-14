namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record RunReport(Guid RunId, Guid SnapshotId, string StandardsVersion, string? Question, string Status,
    IReadOnlyList<string> Files, IReadOnlyList<ReportClaim> Claims, IReadOnlyList<ValidatedFinding> Findings, IReadOnlyList<Evidence> Evidence,
    IReadOnlyList<ToolActivity> Activity, IReadOnlyList<string> Limitations);
