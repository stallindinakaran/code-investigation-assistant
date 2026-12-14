using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Sessions;

public sealed class SessionLifecycleTests
{
    [Test]
    public async Task OwnershipAndPassiveReadsDoNotRefreshIdleDeadline()
    {
        var workspace = new TestWorkspace();
        await workspace.UploadAsync(("Sample.cs", "class Sample {}"));
        Assert.Throws<InvestigationException>(() => workspace.Sessions.Access("other", workspace.Session, true, state => state.Snapshots.Count));
        workspace.Clock.Now += TimeSpan.FromMinutes(59);
        Assert.That(workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Snapshots.Count), Is.EqualTo(1));
        workspace.Clock.Now += TimeSpan.FromMinutes(1);
        Assert.Throws<InvestigationException>(() => workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Id));
    }

    [Test]
    public void ClosingSessionCancelsWorkAndPreventsFurtherAccess()
    {
        var workspace = new TestWorkspace();
        var lifetime = workspace.Sessions.Access(TestWorkspace.Owner, workspace.Session, false, state => state.Lifetime.Token);
        workspace.Sessions.Close(TestWorkspace.Owner, workspace.Session);
        Assert.That(lifetime.IsCancellationRequested, Is.True);
        Assert.Throws<InvestigationException>(() => workspace.Sessions.BeginUpload(TestWorkspace.Owner, workspace.Session));
    }
}
