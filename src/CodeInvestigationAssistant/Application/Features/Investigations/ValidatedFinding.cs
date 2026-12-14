namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record ValidatedFinding(string RuleId, string StandardsVersion, string Obligation, string Classification,
    string Severity, Evidence Evidence, string Impact, string Recommendation, string? MissingContext);
