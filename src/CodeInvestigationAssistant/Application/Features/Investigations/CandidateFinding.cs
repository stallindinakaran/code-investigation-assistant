namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record CandidateFinding(string RuleId, string EvidenceId, string Classification, string Severity,
    string Impact, string Recommendation, string? MissingContext);
