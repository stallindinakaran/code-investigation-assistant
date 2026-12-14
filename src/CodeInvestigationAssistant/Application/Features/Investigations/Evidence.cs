namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed record Evidence(string Id, string Path, int Start, int End, string Excerpt);
