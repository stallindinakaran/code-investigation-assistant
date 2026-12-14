namespace CodeInvestigationAssistant.Application.Features.Sessions;

using CodeInvestigationAssistant.Application.Features.Uploads;
using CodeInvestigationAssistant.Application.Features.Investigations;

internal interface ISessionStore
{
    Guid Create(string owner);
    T Access<T>(string owner, Guid id, bool touch, Func<InvestigationSession, T> action);
    void Close(string owner, Guid id);
    void Sweep();
    void CloseAll();
    void BeginUpload(string owner, Guid id);
    SourceSnapshot PublishUpload(string owner, Guid id, IReadOnlyList<SourceFile> files);
    void EndUpload(Guid id);
    bool TryReserveRun();
    void ReleaseRun();
    void PublishReport(string owner, Guid id, RunReport report, int byteCount);
}
