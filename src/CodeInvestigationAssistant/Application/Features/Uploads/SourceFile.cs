namespace CodeInvestigationAssistant.Application.Features.Uploads;

internal sealed record SourceFile(string Path, string Text, string[] Lines, int ByteCount);
