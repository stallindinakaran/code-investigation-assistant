using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class CodeStructureEvidenceTests
{
    [Test]
    public async Task BookingExcerptsProduceRulesAndDependenciesWithoutAssertingPersistence()
    {
        const string policy = """
            public sealed class BookingPolicy
            {
                public decimal CalculateCharge(int hours, bool isMember)
                {
                    if (hours <= 0) throw new ArgumentOutOfRangeException(nameof(hours));
                    decimal charge = hours * 20m;
                    if (isMember) charge *= 0.90m;
                    return charge;
                }
            }
            """;
        const string service = """
            public sealed class BookingService(BookingPolicy policy, IBookingRepository repository)
            {
                public string Book(string customer, int hours, bool member)
                {
                    if (string.IsNullOrWhiteSpace(customer)) throw new ArgumentException("Customer required");
                    var charge = policy.CalculateCharge(hours, member);
                    repository.Save(customer, hours, charge);
                    return "Booked";
                }
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("BookingPolicy.cs", policy), ("BookingService.cs", service));
        var report = new RunEvidenceValidator(TestWorkspace.Catalog()).Validate(Guid.NewGuid(), snapshot, null, """
            {"claims":[{"topic":"flow","kind":"inference","text":"The service persists the booking via repository.Save.","evidenceId":"E2"}],"findings":[]}
            """, [new("E1", "BookingPolicy.cs", 1, 10, policy), new("E2", "BookingService.cs", 1, 10, service)], []);

        Assert.Multiple(() =>
        {
            Assert.That(report.Claims.Any(claim => claim.Topic == "purpose" && claim.Text.Contains("CalculateCharge")), Is.True);
            Assert.That(report.Claims.Any(claim => claim.Topic == "dependencies" && claim.Text.Contains("IBookingRepository")), Is.True);
            Assert.That(report.Claims.Where(claim => claim.Topic == "business rules").Select(claim => claim.Text),
                Has.Some.Contains("hours <= 0").And.Some.Contains("hours * 20m").And.Some.Contains("0.90m").And.Some.Contains("IsNullOrWhiteSpace"));
            Assert.That(report.Claims.Single(claim => claim.Topic == "flow").Text, Does.Contain("request persistence"));
        });
    }
    [Test]
    public async Task SnapshotOverviewCanUseVerifiedCodeFactsWhenTheModelAbstains()
    {
        const string policy = """
            public sealed class BookingPolicy
            {
                public decimal CalculateCharge(int hours, bool isMember)
                {
                    decimal charge = hours * 20m;
                    if (isMember) charge *= 0.90m;
                    return charge;
                }
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("BookingPolicy.cs", policy));
        var report = new RunEvidenceValidator(TestWorkspace.Catalog()).Validate(Guid.NewGuid(), snapshot, "What are these files about?", """
            {"claims":[{"topic":"follow-up","kind":"missing context","text":"Unknown"}],"findings":[]}
            """, [new("E1", "BookingPolicy.cs", 1, 9, policy)], []);

        Assert.Multiple(() =>
        {
            Assert.That(report.Status, Is.EqualTo("succeeded"));
            Assert.That(report.Claims.All(claim => claim.Topic == "follow-up" && claim.EvidenceId == "E1"), Is.True);
            Assert.That(report.Claims.Select(claim => claim.Text), Has.Some.Contains("CalculateCharge").And.Some.Contains("0.90m"));
        });
    }
}
