using System.Text.Json;
using CodeInvestigationAssistant.Infrastructure.Model;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class AzureModelResponseTests
{
    [TestCase("""{"tools":[{"name":"read","arguments":"{\"path\":\"Program.cs\"}"}]}""")]
    [TestCase("""{"tools":[{"name":"read","arguments":{"path":"Program.cs"}}]}""")]
    public void ParsesToolArgumentsInBothJsonRepresentations(string json)
    {
        var reply = AzureOpenAiModelClient.ParseResponse(json, 10);
        var tool = reply.Tools.Single();
        Assert.That(tool.Name, Is.EqualTo("read"));
        using var arguments = JsonDocument.Parse(tool.Arguments);
        Assert.That(arguments.RootElement.GetProperty("path").GetString(), Is.EqualTo("Program.cs"));
    }

    [TestCase("""{"tools":{}}""")]
    [TestCase("""{"tools":[{"name":"read","arguments":[] }]}""")]
    [TestCase("[]")]
    public void RejectsMalformedProviderResponses(string json) =>
        Assert.Throws<JsonException>(() => AzureOpenAiModelClient.ParseResponse(json, 10));

    [Test]
    public void RefusesToSendAResourceKeyToANonAzureHost() =>
        Assert.Throws<ArgumentException>(() => new AzureOpenAiModelClient(new Uri("https://openai.example.com/"), "fixture", "fixture-key"));

    [TestCase(401, true, "401 when using the resource key")]
    [TestCase(401, false, "401 when using Azure CLI sign-in")]
    [TestCase(403, true, "network access")]
    [TestCase(403, false, "inference permissions")]
    [TestCase(404, true, "deployment")]
    [TestCase(429, true, "throttling")]
    public void ReportsAnActionableProviderFailure(int status, bool usesApiKey, string message) =>
        Assert.That(AzureOpenAiModelClient.DescribeProviderError(status, usesApiKey), Does.Contain(message));
}
