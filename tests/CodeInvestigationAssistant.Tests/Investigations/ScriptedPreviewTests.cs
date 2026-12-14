using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Infrastructure.Model;
using CodeInvestigationAssistant.Tests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class ScriptedPreviewTests
{
    [Test]
    public async Task RealProjectMetadataDoesNotBecomePurposeEvidence()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync((".gitignore", "**/bin/"),
            (".vscode/extensions.json", """{"recommendations":["ms-dotnettools.csdevkit"]}"""),
            ("Program.cs", "Console.WriteLine(\"Hello\");"));
        var runner = CreatePreview(workspace);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var initial = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        var followUp = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, "What is the app about?", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(initial.Claims.All(claim => claim.Kind == "missing context"), Is.True);
            Assert.That(followUp.Claims.Single().Kind, Is.EqualTo("missing context"));
            Assert.That(initial.Limitations, Has.Some.Contains("Scripted preview only"));
        });
    }

    [Test]
    public async Task OverviewFollowUpUsesExplicitFixturePurpose()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Fixture.cs", "// Fixture purpose: Calculate a discount."));
        var runner = CreatePreview(workspace);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);
        await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        var followUp = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, "What is the app about?", CancellationToken.None);

        Assert.That(followUp.Claims.Single().Text, Is.EqualTo("// Fixture purpose: Calculate a discount."));
    }

    private static InvestigationRunner CreatePreview(TestWorkspace workspace)
    {
        var catalog = TestWorkspace.Catalog();
        return new InvestigationRunner(workspace.Sessions, new ScriptedModelClient(), new SnapshotToolDispatcher(),
            new RunEvidenceValidator(catalog), catalog, NullLogger<InvestigationRunner>.Instance);
    }
}
