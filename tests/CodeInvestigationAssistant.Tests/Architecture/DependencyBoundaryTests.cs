using CodeInvestigationAssistant.Application.Features.Sessions;

namespace CodeInvestigationAssistant.Tests.Architecture;

public sealed class DependencyBoundaryTests
{
    [Test]
    public void ApplicationPortSignaturesDoNotExposeTransportOrProviderTypes()
    {
        var ports = typeof(ISessionStore).Assembly.GetTypes().Where(type => type.IsInterface &&
            type.Namespace?.StartsWith("CodeInvestigationAssistant.Application.", StringComparison.Ordinal) == true);
        var signatures = ports.SelectMany(port => port.GetMethods()).Select(method =>
            $"{method.ReturnType} {string.Join(' ', method.GetParameters().Select(parameter => parameter.ParameterType.ToString()))}");
        Assert.That(signatures, Has.None.Matches<string>(signature =>
            signature.Contains("Microsoft.AspNetCore", StringComparison.Ordinal) ||
            signature.Contains("Azure.", StringComparison.Ordinal) ||
            signature.Contains("OpenAI.", StringComparison.Ordinal)));
    }
}
