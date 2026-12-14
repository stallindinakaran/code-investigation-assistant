using System.IO.Compression;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Uploads;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Uploads;

public sealed class UploadBatchTests
{
    [Test]
    public async Task UnsafeBatchLeavesThePriorSnapshotIntact()
    {
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Good.cs", "first\r\nsecond"));
        Assert.ThrowsAsync<InvestigationException>(async () => await workspace.UploadAsync(("Next.cs", "next"), ("../Unsafe.cs", "unsafe")));
        Assert.ThrowsAsync<InvestigationException>(async () => await workspace.UploadAsync(("GOOD.cs", "duplicate")));
        Assert.That(snapshot.Files["Good.cs"].Lines, Is.EqualTo(new[] { "first", "second" }));
        Assert.That(workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Snapshots.Count), Is.EqualTo(1));
    }

    [TestCase("src/Sample.cs", true)]
    [TestCase("../Sample.cs", false)]
    [TestCase("src/nested.zip", false)]
    public async Task ZipEntriesMustBeRegularRelativeTextFiles(string name, bool accepted)
    {
        var workspace = new TestWorkspace();
        using var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            await writer.WriteAsync("class Sample {}");
        }
        archive.Position = 0;
        var handler = new AcceptUploadBatchHandler(workspace.Sessions);
        if (accepted)
        {
            var snapshot = await handler.AcceptAsync(TestWorkspace.Owner, workspace.Session, Enumerate(archive), CancellationToken.None);
            Assert.That(snapshot.Files.Keys, Is.EquivalentTo(new[] { name }));
        }
        else
            Assert.ThrowsAsync<InvestigationException>(async () =>
                await handler.AcceptAsync(TestWorkspace.Owner, workspace.Session, Enumerate(archive), CancellationToken.None));
    }

    private static async IAsyncEnumerable<UploadPart> Enumerate(Stream body)
    {
        await Task.CompletedTask;
        yield return new UploadPart("sources.zip", body);
    }
}
