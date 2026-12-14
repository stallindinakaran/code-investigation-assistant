using System.Text.Json;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Standards;
using CodeInvestigationAssistant.Application.Features.Uploads;
using Microsoft.Extensions.Logging;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed class InvestigationRunner : IInvestigationRunner
{
    #region Member Variables

    /// <summary>Represents the <see cref="ISessionStore"/> that provides the browser-owned investigation state.</summary>
    private readonly ISessionStore _sessions;

    /// <summary>Represents the <see cref="IInvestigationModel"/> that provides the configured analysis provider.</summary>
    private readonly IInvestigationModel _model;

    /// <summary>Represents the <see cref="SnapshotToolDispatcher"/> that provides the snapshot-bound tool dispatcher.</summary>
    private readonly SnapshotToolDispatcher _tools;

    /// <summary>Represents the <see cref="RunEvidenceValidator"/> that provides the accepted report validator.</summary>
    private readonly RunEvidenceValidator _validator;

    /// <summary>Represents the <see cref="StandardsCatalog"/> that provides the pinned review standards.</summary>
    private readonly StandardsCatalog _catalog;

    /// <summary>Represents the <see cref="ILogger{InvestigationRunner}"/> that provides the safe operational logger.</summary>
    private readonly ILogger<InvestigationRunner> _logger;

    #endregion

    #region Constructors

    /// <param name="sessions">The <see cref="ISessionStore"/> that represents the browser-owned investigation state.</param>
    /// <param name="model">The <see cref="IInvestigationModel"/> that represents the configured analysis provider.</param>
    /// <param name="tools">The <see cref="SnapshotToolDispatcher"/> that represents the snapshot-bound tool dispatcher.</param>
    /// <param name="validator">The <see cref="RunEvidenceValidator"/> that represents the accepted report validator.</param>
    /// <param name="catalog">The <see cref="StandardsCatalog"/> that represents the pinned review standards.</param>
    /// <param name="logger">The <see cref="ILogger{InvestigationRunner}"/> that represents the safe operational logger.</param>
    public InvestigationRunner(ISessionStore sessions, IInvestigationModel model, SnapshotToolDispatcher tools,
        RunEvidenceValidator validator, StandardsCatalog catalog, ILogger<InvestigationRunner> logger)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _tools = tools ?? throw new ArgumentNullException(nameof(tools));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    #endregion

    public string Destination => _model.Destination;
    public bool IsPreview => _model.IsPreview;

    #region Investigation Methods

    /// <summary>Represents the method that records consent for the current provider and snapshot.</summary>
    public void Confirm(string owner, Guid sessionId, Guid snapshotId)
    {
        _sessions.Access(owner, sessionId, true, session =>
        {
            if (!session.Snapshots.ContainsKey(snapshotId))
                throw new InvestigationException("Snapshot is unavailable.");
            session.Consents[snapshotId] = _model.Destination;
            return true;
        });
    }

    /// <summary>Represents the method that processes an initial analysis or follow-up under a finite run budget.</summary>
    public async Task<RunReport> RunAsync(string owner, Guid sessionId, Guid snapshotId, string? question, CancellationToken cancellationToken)
    {
        if (question is { Length: > 800 } || (question is not null && string.IsNullOrWhiteSpace(question)))
            throw new InvestigationException("Enter a question of up to 800 characters.");
        if (!_sessions.TryReserveRun())
            throw new InvestigationException("Investigation capacity reached. Try again when another run finishes.");

        var activity = new List<ToolActivity>();
        var operationId = Guid.NewGuid();
        CancellationTokenSource? active = null;
        using var deadline = new CancellationTokenSource(InvestigationLimits.RunTimeout);
        try
        {
            var state = _sessions.Access(owner, sessionId, true, session =>
            {
                if (!session.Snapshots.TryGetValue(snapshotId, out var snapshot) ||
                    !session.Consents.TryGetValue(snapshotId, out var destination) || destination != _model.Destination)
                    throw new InvestigationException("Confirm source sharing for this snapshot before analysis.");
                if (session.ActiveRun is not null)
                    throw new InvestigationException("An analysis is already running in this session.");
                var history = session.Reports.GetValueOrDefault(snapshotId)?.TakeLast(2).ToArray() ?? [];
                if (question is not null && history.Length == 0)
                    throw new InvestigationException("Complete the initial analysis before asking a follow-up.");

                active = CancellationTokenSource.CreateLinkedTokenSource(session.Lifetime.Token, deadline.Token, cancellationToken);
                session.ActiveRun = active;
                session.Outcomes[snapshotId] = new RunUpdate("running", []);
                return (snapshot, history);
            });

            var report = await ExecuteAsync(owner, sessionId, state.snapshot, question, state.history, activity, active!.Token);
            if (IsPreview)
                report = report with { Limitations = ["Scripted preview only. It reads labeled synthetic fixtures and does not interpret real source.",
                    .. report.Limitations] };
            _sessions.PublishReport(owner, sessionId, report, JsonSerializer.SerializeToUtf8Bytes(report).Length);
            Update(owner, sessionId, snapshotId, report.Status, activity);
            _logger.LogInformation("Investigation {OperationId} ended with {Status} after {ToolCount} tool actions",
                operationId, report.Status, activity.Count);
            return report;
        }
        catch (OperationCanceledException) when (active is not null)
        {
            var status = deadline.IsCancellationRequested ? "limited" : "cancelled";
            Update(owner, sessionId, snapshotId, status, activity);
            _logger.LogInformation("Investigation {OperationId} ended with {Status}", operationId, status);
            throw new InvestigationException(status == "limited" ? "The analysis reached its time limit." : "The analysis was cancelled.");
        }
        catch (InvestigationException) when (active is not null)
        {
            Update(owner, sessionId, snapshotId, "failed", activity);
            _logger.LogWarning("Investigation {OperationId} ended with {Status}", operationId, "failed");
            throw;
        }
        catch (Exception exception) when (active is not null && (exception is JsonException or InvalidDataException or HttpRequestException or InvalidOperationException))
        {
            Update(owner, sessionId, snapshotId, "failed", activity);
            _logger.LogWarning("Investigation {OperationId} ended with {Status}", operationId, "failed");
            throw new InvestigationException("The analysis service did not return a usable result.");
        }
        finally
        {
            if (active is not null)
            {
                TryAccess(owner, sessionId, session => session.ActiveRun = null);
                active.Dispose();
            }
            _sessions.ReleaseRun();
        }
    }

    /// <summary>Represents the method that executes the model and tool loop.</summary>
    private async Task<RunReport> ExecuteAsync(string owner, Guid sessionId, SourceSnapshot snapshot, string? question,
        RunReport[] history, List<ToolActivity> activity, CancellationToken cancellationToken)
    {
        var runId = Guid.NewGuid();
        var evidence = new List<Evidence>();
        var results = new List<object>();
        var continuations = new ToolContinuationState();
        var candidates = _model.SeedSourceEvidence ? StarterReads(snapshot).Take(12).ToArray() : [];
        if (candidates.Length > 0)
        {
            foreach (var request in candidates.Take(3))
                RecordToolResult(_tools.Execute(snapshot, request, evidence, continuations, cancellationToken), evidence, results, activity);
            if (activity.Count > 0)
                Update(owner, sessionId, snapshot.Id, "running", activity);
        }

        if (StandardsFollowUp.Applies(question) &&
            evidence.Any(item => item.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
            return _validator.Validate(runId, snapshot, question, """{"claims":[],"findings":[]}""", evidence, activity);

        RunReport? firstDraft = null;
        var inputBudget = InvestigationLimits.ContextPerRun;
        var outputBudget = InvestigationLimits.OutputPerRun;
        for (var turn = 0; turn < InvestigationLimits.ModelRequests; turn++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var payload = JsonSerializer.Serialize(new
            {
                question, turn, repair = firstDraft is not null,
                missingTopics = firstDraft?.Claims.Where(claim => claim.Kind == "missing context")
                    .Select(claim => claim.Topic).Distinct(),
                standardsVersion = _catalog.Version, rules = _catalog.Select(snapshot.Files.Keys),
                history = history.Select(report => report.Claims.Take(4)), toolResults = results
            });
            // Count the serialized request conservatively by bytes plus fixed server-side instruction/envelope overhead.
            var charge = JsonSerializer.SerializeToUtf8Bytes(payload).Length + 2048;
            if (charge > InvestigationLimits.ContextPerRequest || charge > inputBudget || outputBudget <= 0)
                break;
            inputBudget -= charge;
            var permittedOutput = Math.Min(InvestigationLimits.OutputPerRequest, outputBudget);

            _sessions.Access(owner, sessionId, false, session =>
                session.Consents.GetValueOrDefault(snapshot.Id) == _model.Destination ? true :
                    throw new InvestigationException("Source sharing approval is unavailable."));
            var reply = await _model.RespondAsync(payload, permittedOutput, cancellationToken);
            if (reply.OutputTokens < 0 || reply.OutputTokens > permittedOutput)
                break;
            outputBudget -= reply.OutputTokens;
            if (reply.FinalJson is not null && reply.Tools.Count == 0)
            {
                var report = _validator.Validate(runId, snapshot, question, reply.FinalJson, evidence, activity, allowLocalOverview: !_model.IsPreview);
                if (!_model.SeedSourceEvidence)
                    return report;
                if (firstDraft is not null)
                    return MergeDrafts(firstDraft, report);
                if (!report.Claims.Any(claim => claim.Kind == "missing context"))
                    return report;

                firstDraft = report;
                foreach (var request in candidates.Skip(3).Take(Math.Min(2, InvestigationLimits.ToolAttempts - activity.Count)))
                    RecordToolResult(_tools.Execute(snapshot, request, evidence, continuations, cancellationToken), evidence, results, activity);
                Update(owner, sessionId, snapshot.Id, "running", activity);
                continue;
            }

            if (reply.Tools.Count == 0)
                throw new InvestigationException("The analysis service returned an empty response.");
            foreach (var request in reply.Tools)
            {
                if (activity.Count >= InvestigationLimits.ToolAttempts)
                    break;
                var result = _tools.Execute(snapshot, request, evidence, continuations, cancellationToken);
                RecordToolResult(result, evidence, results, activity);
                Update(owner, sessionId, snapshot.Id, "running", activity);
            }
            if (activity.Count >= InvestigationLimits.ToolAttempts)
                break;
        }

        if (firstDraft is not null)
            return firstDraft with { Status = "limited", Evidence = evidence.ToArray(), Activity = activity.ToArray(),
                Limitations = [.. firstDraft.Limitations, "The investigation reached its execution budget before revisiting every missing topic."] };

        var partial = _validator.Validate(runId, snapshot, question, """{"claims":[],"findings":[]}""", evidence, activity);
        return partial with { Status = "limited", Limitations = [.. partial.Limitations, "The investigation reached its execution budget."] };
    }

    /// <summary>Represents the method that selects short documentation and entry-point reads from the uploaded snapshot.</summary>
    private static IEnumerable<ToolRequest> StarterReads(SourceSnapshot snapshot)
    {
        const int MaxExcerptBytes = 620;
        var candidates = snapshot.Files.Values
            .Select(file => (File: file, Name: file.Path.Split('/')[^1].ToLowerInvariant()))
            .Where(entry => entry.File.Lines.Length > 0 &&
                !entry.File.Path.Split('/').Any(segment => segment is ".git" or ".github" or ".vscode" or "bin" or "obj" or "node_modules"))
            .Select(entry => (entry.File, Rank: entry.Name switch
            {
                "readme.md" or "readme.txt" or "readme" => 0,
                "program.cs" or "main.py" or "main.go" or "app.py" or "index.ts" or "app.ts" => 1,
                ".gitignore" => 9,
                _ when System.IO.Path.GetExtension(entry.Name) is ".csproj" or ".fsproj" ||
                    entry.Name is "package.json" or "pyproject.toml" or "go.mod" or "cargo.toml" => 2,
                _ when (entry.Name.Contains("service", StringComparison.Ordinal) || entry.Name.Contains("policy", StringComparison.Ordinal) ||
                    entry.Name.Contains("handler", StringComparison.Ordinal) || entry.Name.Contains("controller", StringComparison.Ordinal)) &&
                    IsImplementation(entry.Name) && !entry.File.Lines.Take(20).Any(line => line.Contains(" interface ", StringComparison.Ordinal)) => 3,
                _ when IsImplementation(entry.Name) => 4,
                _ => 9
            }))
            .Where(entry => entry.Rank < 9)
            .OrderBy(entry => entry.File.Path.Split('/').Any(segment => new[] { "tests", "test", "samples", "sample", "examples", "example" }
                .Contains(segment, StringComparer.OrdinalIgnoreCase)))
            .ThenBy(entry => entry.Rank)
            .ThenBy(entry => entry.File.Path.Length)
            .ThenBy(entry => entry.File.Path, StringComparer.Ordinal);

        foreach (var entry in candidates)
        {
            var bytes = 0;
            var count = 0;
            foreach (var line in entry.File.Lines.Take(16))
            {
                bytes += JsonSerializer.SerializeToUtf8Bytes(line).Length;
                if (bytes > MaxExcerptBytes)
                    break;
                count++;
            }
            if (count == 0)
                continue;

            yield return new ToolRequest("read", JsonSerializer.Serialize(new { path = entry.File.Path, start = 1, end = count }));
        }
    }

    /// <summary>Represents the method that identifies implementation file extensions.</summary>
    private static bool IsImplementation(string name) =>
        System.IO.Path.GetExtension(name) is ".cs" or ".fs" or ".razor" or ".py" or ".ts" or ".js" or ".java" or ".go" or ".rs";

    /// <summary>Represents the method that combines grounded claims from the two validated passes.</summary>
    private static RunReport MergeDrafts(RunReport first, RunReport second)
    {
        var supported = first.Claims.Concat(second.Claims).Where(claim => claim.EvidenceId is not null).Distinct().ToArray();
        var unresolved = first.Claims.Concat(second.Claims).Where(claim => claim.Kind == "missing context" &&
            !supported.Any(answer => answer.Topic == claim.Topic)).DistinctBy(claim => claim.Topic).ToArray();
        var findings = first.Findings.Concat(second.Findings).DistinctBy(finding => (finding.RuleId, finding.Evidence.Id)).ToArray();
        return second with
        {
            Claims = [.. supported, .. unresolved],
            Findings = findings,
            Status = supported.Length == 0 && findings.Length == 0 ? "insufficient-evidence" :
                unresolved.Length > 0 ? "partial" : "succeeded",
            Limitations = first.Limitations.Concat(second.Limitations)
                .Where(limitation => supported.Length == 0 || !limitation.StartsWith("No proposed claim", StringComparison.Ordinal))
                .Distinct().ToArray()
        };
    }

    /// <summary>Represents the method that records an actual tool result and its validated evidence candidates.</summary>
    private static void RecordToolResult(ToolResult result, List<Evidence> evidence, List<object> results, List<ToolActivity> activity)
    {
        evidence.AddRange(result.Evidence);
        results.Add(new { tool = result.Activity.Tool, payload = result.Payload, truncated = result.Activity.Truncated });
        activity.Add(result.Activity);
    }

    /// <summary>Represents the method that cancels work in an owned session.</summary>
    public void Cancel(string owner, Guid sessionId)
    {
        var source = _sessions.Access(owner, sessionId, true, session => session.ActiveRun);
        try
        {
            source?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The run already ended.
        }
    }

    /// <summary>Represents the method that publishes actual safe run activity.</summary>
    private void Update(string owner, Guid sessionId, Guid snapshotId, string status, List<ToolActivity> activity) =>
        TryAccess(owner, sessionId, session => session.Outcomes[snapshotId] = new RunUpdate(status, activity.ToArray()));

    /// <summary>Represents the method that updates a session only while it remains live.</summary>
    private void TryAccess(string owner, Guid sessionId, Action<InvestigationSession> action)
    {
        try
        {
            _sessions.Access(owner, sessionId, false, session =>
            {
                action(session);
                return true;
            });
        }
        catch (InvestigationException)
        {
            // Session closure makes the pending update irrelevant.
        }
    }

    #endregion
}
