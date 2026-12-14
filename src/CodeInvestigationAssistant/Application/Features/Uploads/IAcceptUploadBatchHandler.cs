namespace CodeInvestigationAssistant.Application.Features.Uploads;

internal interface IAcceptUploadBatchHandler
{
    Task<SourceSnapshot> AcceptAsync(string owner, Guid sessionId, IAsyncEnumerable<UploadPart> parts, CancellationToken cancellationToken);
}
