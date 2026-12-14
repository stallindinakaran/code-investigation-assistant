namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record ModelReply(IReadOnlyList<ToolRequest> Tools, string? FinalJson, int OutputTokens);
