namespace CodeInvestigationAssistant.Application.Features.Sessions;

internal sealed class InvestigationSession(string owner, DateTimeOffset now)
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Owner { get; } = owner;
    public DateTimeOffset LastAction { get; set; } = now;
    public bool Closed { get; set; }
    public bool Uploading { get; set; }
    public int SourceBytes { get; set; }
    public int ReportBytes { get; set; }
    public Dictionary<Guid, Uploads.SourceSnapshot> Snapshots { get; } = [];
    public Dictionary<Guid, string> Consents { get; } = [];
    public Dictionary<Guid, List<Investigations.RunReport>> Reports { get; } = [];
    public Dictionary<Guid, Investigations.RunUpdate> Outcomes { get; } = [];
    public CancellationTokenSource Lifetime { get; } = new();
    public CancellationTokenSource? ActiveRun { get; set; }
}
