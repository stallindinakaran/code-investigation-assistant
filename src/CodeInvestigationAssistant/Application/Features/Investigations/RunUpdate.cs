namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record RunUpdate(string Status, IReadOnlyList<ToolActivity> Activity);
