namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal interface IInvestigationModel
{
    string Destination { get; }
    bool IsPreview => false;
    bool SeedSourceEvidence => false;
    Task<ModelReply> RespondAsync(string request, int maxOutputTokens, CancellationToken cancellationToken);
}
