namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record CandidateReport(ReportClaim[] Claims, CandidateFinding[] Findings);
