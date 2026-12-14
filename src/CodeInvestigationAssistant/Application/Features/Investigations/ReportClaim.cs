namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record ReportClaim(string Topic, string Kind, string Text, string? EvidenceId);
