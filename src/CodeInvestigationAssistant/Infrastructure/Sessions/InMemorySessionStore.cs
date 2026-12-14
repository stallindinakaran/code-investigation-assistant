using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Uploads;

namespace CodeInvestigationAssistant.Infrastructure.Sessions;

internal sealed class InMemorySessionStore : ISessionStore
{
    #region Member Variables

    /// <summary>Represents the <see cref="TimeProvider"/> that supplies the session clock.</summary>
    private readonly TimeProvider _clock;

    /// <summary>Represents the <see cref="Dictionary{TKey,TValue}"/> that serializes session state changes.</summary>
    private readonly Dictionary<Guid, InvestigationSession> _sessions = [];

    /// <summary>Represents the <see cref="HashSet{T}"/> that reserves capacity for in-flight uploads.</summary>
    private readonly HashSet<Guid> _uploads = [];

    /// <summary>Represents the <see cref="Int32"/> that counts reserved runs.</summary>
    private int _runs;

    #endregion

    #region Constructors

    /// <param name="clock">The <see cref="TimeProvider"/> that represents the session clock.</param>
    public InMemorySessionStore(TimeProvider clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    #endregion

    #region Session Methods

    /// <summary>Represents the method that creates a browser-owned session.</summary>
    public Guid Create(string owner)
    {
        Sweep();
        lock (_sessions)
        {
            if (_sessions.Count >= InvestigationLimits.SessionCount)
                throw new InvestigationException("Session capacity reached. Delete an existing investigation first.");

            var session = new InvestigationSession(owner, _clock.GetUtcNow());
            _sessions.Add(session.Id, session);
            return session.Id;
        }
    }

    /// <summary>Represents the method that executes an operation while ownership and liveness hold.</summary>
    public T Access<T>(string owner, Guid id, bool touch, Func<InvestigationSession, T> action)
    {
        Sweep();
        lock (_sessions)
        {
            if (!_sessions.TryGetValue(id, out var session) || session.Owner != owner || session.Closed ||
                _clock.GetUtcNow() - session.LastAction >= InvestigationLimits.IdleTimeout)
                throw new InvestigationException("Investigation is unavailable.");

            var result = action(session);
            if (touch)
                session.LastAction = _clock.GetUtcNow();
            return result;
        }
    }

    /// <summary>Represents the method that deletes an investigation.</summary>
    public void Close(string owner, Guid id)
    {
        var session = Access(owner, id, false, value => Remove(value));
        Cancel(session);
    }

    /// <summary>Represents the method that expires idle investigations.</summary>
    public void Sweep()
    {
        InvestigationSession[] removed;
        lock (_sessions)
        {
            var now = _clock.GetUtcNow();
            removed = _sessions.Values.Where(s => now - s.LastAction >= InvestigationLimits.IdleTimeout).ToArray();
            foreach (var session in removed)
                Remove(session);
        }
        foreach (var session in removed)
            Cancel(session);
    }

    /// <summary>Represents the method that closes every session during shutdown.</summary>
    public void CloseAll()
    {
        InvestigationSession[] removed;
        lock (_sessions)
        {
            removed = _sessions.Values.ToArray();
            foreach (var session in removed)
                Remove(session);
        }
        foreach (var session in removed)
            Cancel(session);
    }

    /// <summary>Represents the method that makes a session inaccessible under the state lock.</summary>
    private InvestigationSession Remove(InvestigationSession session)
    {
        session.Closed = true;
        _sessions.Remove(session.Id);
        return session;
    }

    /// <summary>Represents the method that cancels outstanding operations after closure.</summary>
    private static void Cancel(InvestigationSession session)
    {
        session.Lifetime.Cancel();
        session.Lifetime.Dispose();
    }

    #endregion

    #region Publication Methods

    /// <summary>Represents the method that reserves capacity before staging an upload.</summary>
    public void BeginUpload(string owner, Guid id) =>
        Access(owner, id, true, session =>
        {
            if (session.Uploading || !HasCapacity(InvestigationLimits.SubmittedBytes + InvestigationLimits.ExpandedBytes))
                throw new InvestigationException("Upload capacity reached. Try again after current work finishes.");

            session.Uploading = true;
            _uploads.Add(id);
            return true;
        });

    /// <summary>Represents the method that atomically publishes a validated batch.</summary>
    public SourceSnapshot PublishUpload(string owner, Guid id, IReadOnlyList<SourceFile> files) =>
        Access(owner, id, false, session =>
        {
            var previous = session.Snapshots.Values.LastOrDefault();
            var entries = previous is null ? new Dictionary<string, SourceFile>(StringComparer.OrdinalIgnoreCase) :
                new Dictionary<string, SourceFile>(previous.Files, StringComparer.OrdinalIgnoreCase);
            var bytes = files.Sum(file => file.ByteCount);
            if (!session.Uploading || session.SourceBytes + bytes > InvestigationLimits.SessionSourceBytes ||
                entries.Count + files.Count > InvestigationLimits.Entries || session.Snapshots.Count >= 32)
                throw new InvestigationException("This investigation has reached its source or snapshot limit.");

            foreach (var file in files)
                if (!entries.TryAdd(file.Path, file))
                    throw new InvestigationException("The batch contains a path already present in the investigation.");

            var snapshot = new SourceSnapshot(Guid.NewGuid(), entries);
            session.Snapshots.Add(snapshot.Id, snapshot);
            session.SourceBytes += bytes;
            _uploads.Remove(id);
            return snapshot;
        });

    /// <summary>Represents the method that releases an upload reservation.</summary>
    public void EndUpload(Guid id)
    {
        lock (_sessions)
        {
            _uploads.Remove(id);
            if (_sessions.TryGetValue(id, out var session))
                session.Uploading = false;
        }
    }

    /// <summary>Represents the method that reserves a global run slot.</summary>
    public bool TryReserveRun()
    {
        lock (_sessions)
        {
            if (_runs >= InvestigationLimits.ConcurrentRuns || !HasCapacity(InvestigationLimits.SessionReportBytes))
                return false;
            _runs++;
            return true;
        }
    }

    /// <summary>Represents the method that releases a global run slot.</summary>
    public void ReleaseRun()
    {
        lock (_sessions)
            _runs--;
    }

    /// <summary>Represents the method that commits a validated report while the session remains live.</summary>
    public void PublishReport(string owner, Guid id, RunReport report, int byteCount) =>
        Access(owner, id, false, session =>
        {
            if (session.ActiveRun is null || session.ActiveRun.IsCancellationRequested)
                throw new OperationCanceledException();
            if (session.ReportBytes + byteCount > InvestigationLimits.SessionReportBytes || !HasCapacity(byteCount))
                throw new InvestigationException("The report storage limit was reached.");

            if (!session.Reports.TryGetValue(report.SnapshotId, out var reports))
                session.Reports.Add(report.SnapshotId, reports = []);
            reports.Add(report);
            session.ReportBytes += byteCount;
            return true;
        });

    /// <summary>Represents the method that checks unallocated process payload capacity.</summary>
    private bool HasCapacity(int additional) =>
        _sessions.Values.Sum(session => session.SourceBytes + session.ReportBytes) +
        _uploads.Count * (InvestigationLimits.SubmittedBytes + InvestigationLimits.ExpandedBytes) +
        _runs * InvestigationLimits.SessionReportBytes + additional <= InvestigationLimits.ProcessBytes;

    #endregion
}
