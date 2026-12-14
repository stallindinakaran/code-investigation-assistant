using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Sessions;

namespace CodeInvestigationAssistant.Infrastructure.Model;

internal sealed class UnconfiguredModelClient(string message = "Set AzureOpenAI:Endpoint and AzureOpenAI:Deployment before analysis.") : IInvestigationModel
{
    public string Destination => "Azure OpenAI deployment is not configured";

    /// <summary>Represents the method that reports unavailable provider setup without making a network request.</summary>
    public Task<ModelReply> RespondAsync(string request, int maxOutputTokens, CancellationToken cancellationToken) =>
        throw new InvestigationException(message);
}
