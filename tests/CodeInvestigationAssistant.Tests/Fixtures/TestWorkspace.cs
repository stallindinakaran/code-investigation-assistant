using System.Reflection;
using System.Text;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Standards;
using CodeInvestigationAssistant.Application.Features.Uploads;
using CodeInvestigationAssistant.Infrastructure.Sessions;

namespace CodeInvestigationAssistant.Tests.Fixtures;

internal sealed class TestWorkspace
{
    public const string Owner = "browser-a";
    public TestClock Clock { get; } = new();
    public InMemorySessionStore Sessions { get; }
    public Guid Session { get; }
    public TestWorkspace()
    {
        Sessions = new InMemorySessionStore(Clock);
        Session = Sessions.Create(Owner);
    }

    public Task<SourceSnapshot> UploadAsync(params (string Name, string Text)[] files) =>
        new AcceptUploadBatchHandler(Sessions).AcceptAsync(Owner, Session, Parts(files), CancellationToken.None);

    public static StandardsCatalog Catalog()
    {
        using var stream = typeof(ISessionStore).Assembly.GetManifestResourceStream("Investigation.Standards.json")!;
        return new StandardsCatalog(stream);
    }

    private static async IAsyncEnumerable<UploadPart> Parts(IEnumerable<(string Name, string Text)> files)
    {
        await Task.CompletedTask;
        foreach (var (name, text) in files)
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(text));
            yield return new UploadPart(name, body);
        }
    }
}
