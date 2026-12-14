using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Reports;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Tests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class InvestigationTests
{
    private const string Candidate = """
        {"claims":[{"topic":"purpose","kind":"observation","text":"return 42;","evidenceId":"E1"},
        {"topic":"dependencies","kind":"observation","text":"uses a SQL database","evidenceId":"E1"}],"findings":[]}
        """;

    [Test]
    public async Task ConsentEvidenceAndExportAreBoundToTheSnapshot()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", "return 42;"));
        var model = new RecordingModel((call, _) => Task.FromResult(call % 2 == 1 ?
            new ModelReply([new ToolRequest("read", """{"path":"Main.cs","start":1,"end":1}""")], null, 20) :
            new ModelReply([], Candidate, 30)));
        var runner = Runner(workspace, model);

        Assert.ThrowsAsync<InvestigationException>(async () =>
            await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None));
        Assert.That(model.Calls, Is.Zero);

        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);
        var report = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(report.Claims.Any(claim => claim.Text == "return 42;"), Is.True);
            Assert.That(report.Claims.Any(claim => claim.Text.Contains("SQL", StringComparison.Ordinal)), Is.False);
            Assert.That(report.Activity.Select(action => action.Tool), Is.EqualTo(new[] { "read" }));
        });
        var followUp = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, "What does this return?", CancellationToken.None);
        Assert.That(followUp.SnapshotId, Is.EqualTo(snapshot.Id));

        var export = new ExportReportHandler(workspace.Sessions);
        Assert.Throws<InvestigationException>(() => export.Export("other", workspace.Session, snapshot.Id));
        var markdown = System.Text.Encoding.UTF8.GetString(export.Export(TestWorkspace.Owner, workspace.Session, snapshot.Id));
        Assert.That(markdown, Does.Contain("Main.cs:1-1").And.Contain("What does this return?"));
        var next = await workspace.UploadAsync(("Other.cs", "class Other {}"));
        Assert.ThrowsAsync<InvestigationException>(async () =>
            await runner.RunAsync(TestWorkspace.Owner, workspace.Session, next.Id, null, CancellationToken.None));
    }

    [Test]
    public async Task CancellationReleasesRunSlot()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", "return 42;"));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new RecordingModel(async (call, token) =>
        {
            if (call == 1)
            {
                started.SetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            return new ModelReply([], Candidate, 30);
        });
        var runner = Runner(workspace, model);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var active = runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        await started.Task;
        runner.Cancel(TestWorkspace.Owner, workspace.Session);
        Assert.ThrowsAsync<InvestigationException>(async () => await active);
        Assert.That(workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Outcomes[snapshot.Id].Status),
            Is.EqualTo("cancelled"));

        var result = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        Assert.That(result.Status, Is.EqualTo("insufficient-evidence"));
    }

    [Test]
    public async Task OversizeSerializedRequestNeverReachesProvider()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", new string('a', 11_000)));
        var model = new RecordingModel((_, _) => Task.FromResult(new ModelReply(
            [new ToolRequest("read", """{"path":"Main.cs","start":1,"end":1}""")], null, 20)));
        var runner = Runner(workspace, model);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var report = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(model.Calls, Is.EqualTo(1));
            Assert.That(report.Status, Is.EqualTo("limited"));
        });
    }

    [Test]
    public async Task ProviderFailureLeavesPriorResultAndSensitiveDetailsOutOfLogs()
    {
        const string privateText = "fixture-only confidential source";
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", privateText));
        var model = new RecordingModel((call, _) => call == 1 ? Task.FromResult(new ModelReply([], Candidate, 30)) :
            Task.FromException<ModelReply>(new HttpRequestException(privateText)));
        var logger = new RecordingLogger<InvestigationRunner>();
        var catalog = TestWorkspace.Catalog();
        var runner = new InvestigationRunner(workspace.Sessions, model, new SnapshotToolDispatcher(),
            new RunEvidenceValidator(catalog), catalog, logger);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);
        var accepted = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);
        var error = Assert.ThrowsAsync<InvestigationException>(async () =>
            await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, privateText, CancellationToken.None));
        var reports = workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Reports[snapshot.Id].ToArray());
        Assert.Multiple(() =>
        {
            Assert.That(reports, Is.EqualTo(new[] { accepted }));
            Assert.That(error!.Message, Does.Not.Contain(privateText));
            Assert.That(logger.Entries, Has.Count.EqualTo(2));
            Assert.That(logger.Entries, Has.None.Contains(privateText));
        });
    }

    [Test]
    public async Task LiveModelGetsPrioritizedSourceAndCanRepairAnUngroundedFirstDraft()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync((".gitignore", "**/bin/"), ("src/Program.cs", "RunInvestigation();"),
            ("README.md", "Investigates uploaded source."));
        var model = new RecordingModel((call, _) => Task.FromResult(new ModelReply([], call == 1 ? Candidate : """
            {"claims":[{"topic":"purpose","kind":"inference","text":"The app investigates uploaded source.","evidenceId":"E1"}],"findings":[]}
            """, 80)), seedSourceEvidence: true);
        var runner = Runner(workspace, model);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var result = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo("partial"));
            Assert.That(model.Calls, Is.EqualTo(2));
            Assert.That(model.LastRequest, Does.Contain("\"repair\":true").And.Contain("Investigates uploaded source."));
            Assert.That(result.Evidence.Select(item => item.Path), Is.EqualTo(new[] { "README.md", "src/Program.cs" }));
            Assert.That(result.Activity.Select(item => item.Tool), Is.EqualTo(new[] { "read", "read" }));
        });
    }

    [Test]
    public async Task UnusableClaimsAfterRepairProduceAnInsufficientEvidenceReport()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Main.cs", "RunInvestigation();"));
        var model = new RecordingModel((_, _) => Task.FromResult(new ModelReply([], Candidate, 20)), seedSourceEvidence: true);
        var runner = Runner(workspace, model);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var result = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(model.Calls, Is.EqualTo(2));
            Assert.That(result.Status, Is.EqualTo("insufficient-evidence"));
            Assert.That(result.Claims.All(claim => claim.Kind == "missing context"), Is.True);
        });
    }

    [Test]
    public async Task PartialFirstDraftKeepsPurposeAndReadsImplementationBeforeFinalizing()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("README.md", "Review uploaded source."),
            ("tests/Checks/Program.cs", "RunTests();"),
            ("src/App/Program.cs", "RegisterAnalysisService();"),
            ("src/App/App.csproj", "<Project />"),
            ("src/App/AnalysisService.cs", "ReturnCitedAnswer();"),
            ("src/App/UploadPolicy.cs", "RejectEmptyUploads();"));
        var model = new RecordingModel((call, _) => Task.FromResult(new ModelReply([], call == 1 ? """
            {"claims":[{"topic":"purpose","kind":"observation","text":"Review uploaded source.","evidenceId":"E1"}],"findings":[]}
            """ : """
            {"claims":[{"topic":"flow","kind":"inference","text":"The analysis service returns a cited answer.","evidenceId":"E5"},
            {"topic":"business rules","kind":"observation","text":"RejectEmptyUploads();","evidenceId":"E4"}],"findings":[]}
            """, 80)), seedSourceEvidence: true);
        var runner = Runner(workspace, model);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);

        var result = await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(model.Calls, Is.EqualTo(2));
            Assert.That(result.Status, Is.EqualTo("partial"));
            Assert.That(result.Claims.Where(claim => claim.EvidenceId is not null).Select(claim => claim.Topic),
                Is.EqualTo(new[] { "purpose", "flow", "business rules" }));
            Assert.That(model.LastRequest, Does.Contain("missingTopics").And.Contain("RejectEmptyUploads();"));
            Assert.That(result.Evidence.Select(item => item.Path), Does.Not.Contain("tests/Checks/Program.cs"));
        });
    }

    private static InvestigationRunner Runner(TestWorkspace workspace, RecordingModel model)
    {
        var catalog = TestWorkspace.Catalog();
        return new InvestigationRunner(workspace.Sessions, model, new SnapshotToolDispatcher(), new RunEvidenceValidator(catalog), catalog, NullLogger<InvestigationRunner>.Instance);
    }
}
