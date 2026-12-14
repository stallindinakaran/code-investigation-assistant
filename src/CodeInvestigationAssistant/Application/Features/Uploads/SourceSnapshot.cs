namespace CodeInvestigationAssistant.Application.Features.Uploads;

internal sealed record SourceSnapshot(Guid Id, IReadOnlyDictionary<string, SourceFile> Files);
