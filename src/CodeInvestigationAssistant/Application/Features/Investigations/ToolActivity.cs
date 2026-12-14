namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record ToolActivity(string Tool, string Status, string Scope, bool Truncated);
