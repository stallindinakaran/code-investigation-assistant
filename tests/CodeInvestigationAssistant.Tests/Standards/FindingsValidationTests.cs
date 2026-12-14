using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Standards;

public sealed class FindingsValidationTests
{
    [Test]
    public async Task RuleEligibilityAndSeverityComeFromVerifiedSource()
    {
        var workspace = new TestWorkspace();
        var line = new string('x', 165);
        var snapshot = await workspace.UploadAsync(("Main.cs", line), ("notes.txt", line));
        var first = new Evidence("E1", "Main.cs", 1, 1, line);
        var second = new Evidence("E2", "notes.txt", 1, 1, line);
        const string candidate = """
            {"claims":[],"findings":[
            {"ruleId":"CS-004","evidenceId":"E1","classification":"defect","severity":"high"},
            {"ruleId":"CS-004","evidenceId":"E2"},
            {"ruleId":"PROC-001","evidenceId":"E1"}]}
            """;
        var catalog = TestWorkspace.Catalog();
        var report = new RunEvidenceValidator(catalog).Validate(Guid.NewGuid(), snapshot, null, candidate, [first, second], []);
        var finding = report.Findings.Single();
        Assert.Multiple(() =>
        {
            Assert.That(finding.StandardsVersion, Is.EqualTo(catalog.Version));
            Assert.That(finding.Obligation, Is.EqualTo("advisory"));
            Assert.That(finding.Severity, Is.EqualTo("low"));
        });
    }
}
