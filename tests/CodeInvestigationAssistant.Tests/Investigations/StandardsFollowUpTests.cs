using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class StandardsFollowUpTests
{
    [TestCase("Does it follow my coding standards?")]
    [TestCase("What are the standards missing?")]
    public async Task ReportsDocumentedGapsAndScopeForStandardsQuestions(string question)
    {
        const string policy = """
            public sealed class BookingPolicy
            {
                public decimal CalculateCharge(int hours, bool member)
                {
                    if (hours <= 0) throw new ArgumentOutOfRangeException(nameof(hours));
                    return hours * 20m;
                }
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("BookingPolicy.cs", policy));
        var report = new RunEvidenceValidator(TestWorkspace.Catalog()).Validate(Guid.NewGuid(), snapshot, question, """
            {"claims":[{"topic":"follow-up","kind":"suggestion","text":"All coding standards are satisfied.","evidenceId":"E1"}],"findings":[]}
            """, [new("E1", "BookingPolicy.cs", 1, 8, policy)], []);

        Assert.Multiple(() =>
        {
            Assert.That(report.Findings.Select(finding => finding.RuleId), Is.EquivalentTo(new[] { "CS-011", "CS-012", "CS-013" }));
            Assert.That(report.Findings.All(finding => finding.Obligation == "mandatory" && finding.Severity == "low"), Is.True);
            Assert.That(report.Claims.Select(claim => claim.Text), Has.Some.Contains("approximate 160-character"));
            Assert.That(report.Claims.Select(claim => claim.Text), Has.None.Contains("All coding standards are satisfied"));
        });
    }

    [Test]
    public async Task PrimaryConstructorDoesNotCountAsAPublicMethod()
    {
        const string service = """
            namespace Demo;
            public sealed class BookingService(BookingPolicy policy, IBookingRepository repository)
            {
                public string Book(string customer, int hours, bool member)
                {
                    if (string.IsNullOrWhiteSpace(customer)) throw new ArgumentException("Customer required");
                    var charge = policy.CalculateCharge(hours, member);
                    repository.Save(customer, hours, charge);
                    return $"Booked for {customer}: {charge:C}";
                }
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("BookingService.cs", service));
        var evidence = new Evidence("E1", "BookingService.cs", 1, service.Split('\n').Length, service);

        var findings = StandardsFollowUp.Check(snapshot, [evidence], TestWorkspace.Catalog()).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(findings.Select(finding => finding.RuleId), Is.EquivalentTo(new[] { "CS-011", "CS-012", "CS-013" }));
            Assert.That(findings.Select(finding => finding.Impact), Has.All.StartWith("`Book`"));
        });
    }

    [Test]
    public async Task ClippedAndDocumentedDeclarationsAreNotReportedAsUndocumented()
    {
        const string source = """
            public sealed class Sample
            {
                /// <summary>Represents the method that calculates the value.</summary>
                /// <param name="value">The <see cref="Int32"/> that represents the input.</param>
                /// <returns>The computed value.</returns>
                public int Calculate(int value) => value * 20;
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("Sample.cs", source));
        var catalog = TestWorkspace.Catalog();
        var full = new Evidence("E1", "Sample.cs", 1, 7, source);
        var clipped = new Evidence("E2", "Sample.cs", 6, 7, string.Join('\n', source.Split('\n').Skip(5)));
        Assert.That(StandardsFollowUp.Check(snapshot, [full, clipped], catalog), Is.Empty);
    }
}
