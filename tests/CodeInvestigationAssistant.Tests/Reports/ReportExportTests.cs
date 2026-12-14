using System.Text;
using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Reports;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Reports;

public sealed class ReportExportTests
{
    [Test]
    public async Task ExportRendersUntrustedEvidenceAsLiteralTextAndExpiresWithSession()
    {
        var workspace = new TestWorkspace();
        const string html = "<script>alert(1)</script>";
        var snapshot = await workspace.UploadAsync(("Sample.html", html));
        var model = new RecordingModel((call, _) => Task.FromResult(call == 1 ?
            new ModelReply([new ToolRequest("read", """{"path":"Sample.html","start":1,"end":1}""")], null, 20) :
            new ModelReply([], """{"claims":[],"findings":[]}""", 20)));
        var catalog = TestWorkspace.Catalog();
        var runner = new InvestigationRunner(workspace.Sessions, model, new SnapshotToolDispatcher(),
            new RunEvidenceValidator(catalog), catalog, Microsoft.Extensions.Logging.Abstractions.NullLogger<InvestigationRunner>.Instance);
        runner.Confirm(TestWorkspace.Owner, workspace.Session, snapshot.Id);
        await runner.RunAsync(TestWorkspace.Owner, workspace.Session, snapshot.Id, null, CancellationToken.None);

        var export = new ExportReportHandler(workspace.Sessions);
        var report = Encoding.UTF8.GetString(export.Export(TestWorkspace.Owner, workspace.Session, snapshot.Id));
        Assert.That(report, Does.Contain($"\n    {html}\n").And.Contain("Tool activity").And.Contain(catalog.Version));
        workspace.Clock.Now += TimeSpan.FromMinutes(60);
        Assert.Throws<InvestigationException>(() => export.Export(TestWorkspace.Owner, workspace.Session, snapshot.Id));
    }
}
