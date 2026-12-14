namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record ToolResult(object Payload, IReadOnlyList<Evidence> Evidence, ToolActivity Activity);
