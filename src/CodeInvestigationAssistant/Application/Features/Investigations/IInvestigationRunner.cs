namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal interface IInvestigationRunner
{
    string Destination { get; }
    bool IsPreview { get; }
    void Confirm(string owner, Guid sessionId, Guid snapshotId);
    Task<RunReport> RunAsync(string owner, Guid sessionId, Guid snapshotId, string? question, CancellationToken cancellationToken);
    void Cancel(string owner, Guid sessionId);
}
