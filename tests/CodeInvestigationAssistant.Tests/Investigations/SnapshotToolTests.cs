using System.Text.Json;
using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class SnapshotToolTests
{
    [Test]
    public async Task SearchContinuationCannotChangeQueryOrRun()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", string.Join('\n', Enumerable.Repeat("literal", 120))));
        var tools = new SnapshotToolDispatcher();
        var cursors = new ToolContinuationState();
        List<Evidence> evidence = [];
        var first = tools.Execute(snapshot, new ToolRequest("search", """{"query":"literal"}"""), evidence, cursors, CancellationToken.None);
        var cursor = JsonSerializer.SerializeToElement(first.Payload).GetProperty("continuation").GetGuid();
        var correct = new ToolRequest("search", JsonSerializer.Serialize(new { query = "literal", continuation = cursor }));
        var changed = new ToolRequest("search", JsonSerializer.Serialize(new { query = "different", continuation = cursor }));

        Assert.Multiple(() =>
        {
            Assert.That(first.Activity.Truncated, Is.True);
            Assert.That(first.Evidence, Has.Count.EqualTo(50));
            Assert.That(tools.Execute(snapshot, correct, evidence, cursors, CancellationToken.None).Evidence[0].Start, Is.EqualTo(51));
            Assert.That(tools.Execute(snapshot, changed, evidence, cursors, CancellationToken.None).Activity.Status, Is.EqualTo("denied"));
            Assert.That(tools.Execute(snapshot, correct, evidence, new ToolContinuationState(), CancellationToken.None).Activity.Status,
                Is.EqualTo("denied"));
        });
    }

    [TestCase("shell", "{}")]
    [TestCase("read", """{"path":"../Main.cs","start":1,"end":1}""")]
    [TestCase("read", """{"path":"Main.cs","start":1,"end":2}""")]
    public async Task OutOfScopeRequestsProduceNoEvidence(string tool, string arguments)
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", "return 42;"));
        var result = new SnapshotToolDispatcher().Execute(snapshot, new ToolRequest(tool, arguments), [], new ToolContinuationState(),
            CancellationToken.None);
        Assert.That(result.Evidence, Is.Empty);
        Assert.That(result.Activity.Status, Is.EqualTo("denied"));
    }
}
