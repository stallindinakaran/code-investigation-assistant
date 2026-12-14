using System.Text.Json;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Standards;
using CodeInvestigationAssistant.Application.Features.Uploads;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed class RunEvidenceValidator
{
    #region Member Variables

    /// <summary>Represents the <see cref="StandardsCatalog"/> that verifies versioned rule eligibility.</summary>
    private readonly StandardsCatalog _catalog;

    #endregion

    #region Constructors

    /// <param name="catalog">The <see cref="StandardsCatalog"/> that represents the approved standards.</param>
    public RunEvidenceValidator(StandardsCatalog catalog)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    #endregion

    #region Validation Methods

    /// <summary>Represents the method that independently verifies evidence and constructs an accepted report.</summary>
    public RunReport Validate(Guid runId, SourceSnapshot snapshot, string? question, string json,
        IReadOnlyList<Evidence> evidence, IReadOnlyList<ToolActivity> activity, bool allowLocalOverview = true)
    {
        var candidate = JsonSerializer.Deserialize<CandidateReport>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (candidate?.Claims is null || candidate.Findings is null || candidate.Claims.Length > 24 || candidate.Findings.Length > 16)
            throw new InvestigationException("The analysis service returned an invalid report.");

        var verified = evidence.Where(item => MatchesSource(snapshot, item)).ToDictionary(item => item.Id);
        var topics = new[] { "purpose", "flow", "business rules", "dependencies", "follow-up" };
        var claims = new List<ReportClaim>();
        var standardsQuestion = StandardsFollowUp.Applies(question);
        foreach (var claim in candidate.Claims)
        {
            if (standardsQuestion || claim is null || string.IsNullOrWhiteSpace(claim.Text) || claim.Text.Length > 800 || !topics.Contains(claim.Topic))
                continue;

            if (claim.Kind == "missing context")
            {
                claims.Add(new ReportClaim(claim.Topic, claim.Kind, "Insufficient source evidence to verify this topic.", null));
                continue;
            }
            if (claim.EvidenceId is null || !verified.TryGetValue(claim.EvidenceId, out var anchor))
                continue;

            // Observations are verbatim. Interpretations remain visibly tentative even with a valid citation.
            if (claim.Kind == "observation" && anchor.Excerpt.Contains(claim.Text, StringComparison.Ordinal))
                claims.Add(claim);
            if ((claim.Kind is "inference" or "suggestion") && !ClaimsExternalVerification(claim.Text) &&
                !(anchor.Excerpt.Contains(".Save(", StringComparison.Ordinal) && ClaimsPersistenceOutcome(claim.Text)))
                claims.Add(claim);
        }

        var proposedClaimsAccepted = claims.Count;
        if (question is null)
        {
            // Server-derived observations are constructed only from the syntax that directly supports them.
            var localFacts = ProjectEvidence.Describe(verified.Values)
                .Concat(verified.Values.SelectMany(CodeStructureEvidence.Describe));
            var alreadySupported = claims.Where(claim => claim.EvidenceId is not null).Select(claim => claim.Topic).ToHashSet();
            claims.AddRange(localFacts.GroupBy(claim => claim.Topic)
                .SelectMany(topic => topic.Distinct().Take(alreadySupported.Contains(topic.Key) ? 2 : 6)));
            claims.RemoveAll(claim => claim.Kind == "missing context" &&
                claims.Any(supported => supported.Topic == claim.Topic && supported.EvidenceId is not null));
        }

        if (allowLocalOverview && !standardsQuestion && IsSnapshotOverview(question) &&
            !claims.Any(claim => claim.Topic == "follow-up" && claim.EvidenceId is not null))
        {
            var overview = ProjectEvidence.Describe(verified.Values)
                .Concat(verified.Values.SelectMany(CodeStructureEvidence.Describe))
                .GroupBy(claim => claim.Topic)
                .SelectMany(topic => topic.Distinct().Take(topic.Key == "business rules" ? 4 : 2))
                .Select(claim => claim with { Topic = "follow-up" }).ToArray();
            if (overview.Length > 0)
            {
                claims.RemoveAll(claim => claim.Kind == "missing context");
                claims.AddRange(overview);
            }
        }

        var findings = new List<ValidatedFinding>();
        foreach (var candidateFinding in candidate.Findings)
        {
            if (candidateFinding?.EvidenceId is null || !verified.TryGetValue(candidateFinding.EvidenceId, out var anchor))
                continue;
            var rule = _catalog.Verify(candidateFinding.RuleId, anchor.Path, anchor.Excerpt);
            if (rule is null || findings.Any(existing => existing.RuleId == rule.Id && existing.Evidence.Id == anchor.Id))
                continue;
            findings.Add(CreateFinding(rule, anchor));
        }

        if (standardsQuestion)
        {
            var checkedSource = verified.Values.Where(item => item.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).ToArray();
            findings.AddRange(StandardsFollowUp.Check(snapshot, checkedSource, _catalog).Distinct().Take(20));
            if (checkedSource.Length > 0)
            {
                var evidenceId = checkedSource[0].Id;
                var reviewText = findings.Count == 0
                    ? "No deviations were found by the supported checks on the cited excerpts. Other requirements may need more context."
                    : "The cited findings describe standards gaps in the inspected excerpts. Advisory checks and unverified requirements have separate scope.";
                claims.Add(new ReportClaim("follow-up", "observation", reviewText, evidenceId));
                foreach (var item in checkedSource.Take(8))
                {
                    var lines = item.Excerpt.Split('\n');
                    if (lines.All(line => line.Length <= 160))
                        claims.Add(new ReportClaim("follow-up", "observation",
                            $"CS-004: None of the inspected lines in {item.Path} exceeds the approximate 160-character guideline.", item.Id));
                    else if (_catalog.Verify("CS-004", item.Path, item.Excerpt) is { } rule &&
                        !findings.Any(finding => finding.RuleId == rule.Id && finding.Evidence.Id == item.Id))
                        findings.Add(CreateFinding(rule, item));
                }
            }
        }

        foreach (var topic in question is null ? topics[..4] : topics[4..])
            if (!claims.Any(claim => claim.Topic == topic))
                claims.Add(new ReportClaim(topic, "missing context", "Insufficient source evidence to verify this topic.", null));

        var limitations = new List<string> { "Evidence is limited to the uploaded snapshot. Inferences require reviewer judgment.",
            "Standards assessment is limited to supported checks. No build or runtime behavior was verified." };
        var hasUsableEvidence = claims.Any(claim => claim.EvidenceId is not null) || findings.Count != 0;
        if (!hasUsableEvidence)
            limitations.Add("No proposed claim could be grounded in the source excerpts read during this run.");
        else if (!standardsQuestion && proposedClaimsAccepted < candidate.Claims.Length)
            limitations.Add("Some proposed claims lacked usable evidence.");
        if (standardsQuestion)
            limitations.Add("Registration patterns, dependency guards and intentionally contractual exceptions need contextual review. Build and test claims need independent evidence.");
        if (activity.Any(item => item.Truncated))
            limitations.Add("One or more tool results were limited. Search coverage may be partial.");

        return new RunReport(runId, snapshot.Id, _catalog.Version, question,
            hasUsableEvidence ? "succeeded" : "insufficient-evidence", snapshot.Files.Keys.ToArray(),
            claims, findings, verified.Values.ToArray(), activity.ToArray(), limitations);
    }


    /// <summary>Represents the method that distinguishes deterministic observations from contextual review candidates.</summary>
    private ValidatedFinding CreateFinding(CatalogRule rule, Evidence anchor) =>
        rule.Id switch
        {
            "CS-004" => new(rule.Id, _catalog.Version, rule.Requirement, "improvement", "low", anchor,
                "A long source line can be harder to read.", "Consider wrapping the line at a natural boundary.", null),
            "CS-003" => new(rule.Id, _catalog.Version, rule.Requirement, "improvement", "low", anchor,
                "A long method may be harder to follow.", "Consider decomposition when it improves readability.",
                "Confirm that the excerpt represents a single method and that the change stays in scope."),
            "CS-005" => new(rule.Id, _catalog.Version, rule.Requirement, "potential risk", "unrated", anchor,
                "Synchronous waiting can block work if this expression waits for an asynchronous operation.",
                "Confirm the operation type and use await where an asynchronous path is available.",
                "The excerpt does not establish whether an existing synchronous boundary is required."),
            "CS-007" => new(rule.Id, _catalog.Version, rule.Requirement, "potential risk", "unrated", anchor,
                "Console output used for application logging can bypass established logging controls.",
                "Use the established structured application logger if this is application logging.",
                "Confirm whether the output is a log or an intentional console interface."),
            _ => throw new InvalidOperationException("A verified rule is missing its report mapping.")
        };

    /// <summary>Represents the method that verifies a verbatim inclusive source range.</summary>
    private static bool MatchesSource(SourceSnapshot snapshot, Evidence item) =>
        snapshot.Files.TryGetValue(item.Path, out var source) && item.Start >= 1 && item.End >= item.Start &&
        item.End <= source.Lines.Length && string.Equals(item.Excerpt,
            string.Join('\n', source.Lines[(item.Start - 1)..item.End]), StringComparison.Ordinal);

    /// <summary>Represents the method that recognizes a request for a snapshot overview.</summary>
    private static bool IsSnapshotOverview(string? question) =>
        question?.Trim().TrimEnd('?', '.').ToLowerInvariant() is
            "what are these files about" or "what are the files about" or "what are these files for" or
            "what do these files do" or "what is this code about" or "what is the app about" or
            "what does this code do" or "summarize these files" or "give me an overview";

    /// <summary>Represents the method that identifies claims of persistence beyond the visible save call.</summary>
    private static bool ClaimsPersistenceOutcome(string text) =>
        new[] { "persists the", "persisted", "saved to", "commits the", "persistently stores" }
            .Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));

    /// <summary>Represents the method that rejects assertions about unavailable verification.</summary>
    private static bool ClaimsExternalVerification(string text) =>
        new[] { "verified", "confirmed", "proved", "compliant", "build pass", "tests pass", "executed", "entire repository",
            "searched all", "all files", "complete search" }.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));

    #endregion
}
