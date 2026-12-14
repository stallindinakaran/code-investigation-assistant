using CodeInvestigationAssistant.Application.Features.Investigations;

namespace CodeInvestigationAssistant.Tests.Fixtures;

internal sealed class RecordingModel(Func<int, CancellationToken, Task<ModelReply>> response, bool seedSourceEvidence = false) : IInvestigationModel
{
    public string Destination => "test model";
    public bool SeedSourceEvidence => seedSourceEvidence;
    public string? LastRequest { get; private set; }
    public int Calls { get; private set; }
    public Task<ModelReply> RespondAsync(string request, int maxOutputTokens, CancellationToken cancellationToken)
    {
        LastRequest = request;
        return response(++Calls, cancellationToken);
    }
}
