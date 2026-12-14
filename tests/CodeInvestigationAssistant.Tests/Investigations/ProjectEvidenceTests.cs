using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Tests.Fixtures;

namespace CodeInvestigationAssistant.Tests.Investigations;

public sealed class ProjectEvidenceTests
{
    [Test]
    public async Task PolicyDeclarationsAreReportedAndGenericCohesionFindingsAreExcluded()
    {
        const string policy = """
            public static class UploadPolicy
            {
                public const int MaxFiles = 5;
                public const int MaxBytesPerFile = 40_000;
                public const int MaxTotalBytes = 80_000;
                public const int MaxTotalLines = 1800;
                public const int RequiredContextTokens = 128_000;
            }
            """;
        const string serviceInterface = """
            using System;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Demo;
            public interface ICodeAnalysisService
            {
                Task AnalyzeAsync(CancellationToken cancellationToken);
            }
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("src/UploadPolicy.cs", policy), ("src/ICodeAnalysisService.cs", serviceInterface));
        var catalog = TestWorkspace.Catalog();
        var report = new RunEvidenceValidator(catalog).Validate(Guid.NewGuid(), snapshot, null, """
            {"claims":[{"topic":"business rules","kind":"missing context","text":"Unknown"}],
             "findings":[{"ruleId":"ENG-004","evidenceId":"E2","recommendation":"Split methods."}]}
            """, [new("E1", "src/UploadPolicy.cs", 1, 8, policy), new("E2", "src/ICodeAnalysisService.cs", 1, 9, serviceInterface)], []);
        var claim = report.Claims.Single(claim => claim.Topic == "business rules");

        Assert.Multiple(() =>
        {
            Assert.That(claim.EvidenceId, Is.EqualTo("E1"));
            Assert.That(claim.Text, Does.Contain("declares").And.Contain("5 files").And.Contain("40,000 bytes per file")
                .And.Contain("80,000 total bytes").And.Contain("1,800 total lines").And.Not.Contain("128,000"));
            Assert.That(report.Findings, Is.Empty);
            Assert.That(catalog.Select(["src/ICodeAnalysisService.cs"]).Any(rule => rule.Id == "ENG-004"), Is.False);
        });
    }

    [Test]
    public async Task VerifiedStartupAndPackageDeclarationsFillUnsupportedTopics()
    {
        const string startup = """
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddScoped<ICodeAnalysisService, AzureCodeAnalysisService>();
            var app = builder.Build();
            """;
        const string project = """
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <ItemGroup><PackageReference Include="OpenAI" Version="2.15.0" />
            """;
        var workspace = new TestWorkspace();
        var snapshot = await workspace.UploadAsync(("src/Program.cs", startup), ("src/App.csproj", project),
            ("samples/Program.cs", startup.Replace("AzureCodeAnalysisService", "BookingService")));
        const string sample = """
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddScoped<ICodeAnalysisService, BookingService>();
            var app = builder.Build();
            """;
        var report = new RunEvidenceValidator(TestWorkspace.Catalog()).Validate(Guid.NewGuid(), snapshot, null, """
            {"claims":[{"topic":"dependencies","kind":"missing context","text":"Unknown"}],"findings":[]}
            """, [new("E1", "src/Program.cs", 1, 3, startup), new("E2", "src/App.csproj", 1, 2, project),
                new("E3", "samples/Program.cs", 1, 3, sample)], []);

        Assert.Multiple(() =>
        {
            Assert.That(report.Claims.Any(claim => claim.Topic == "flow" && claim.EvidenceId == "E1"), Is.True);
            Assert.That(report.Claims.Any(claim => claim.Topic == "dependencies" && claim.Text.Contains("OpenAI") &&
                claim.EvidenceId == "E2"), Is.True);
            Assert.That(report.Claims.Any(claim => claim.Topic == "dependencies" && claim.Kind == "missing context"), Is.False);
            Assert.That(report.Claims.Any(claim => claim.EvidenceId == "E3"), Is.False);
            Assert.That(report.Claims.Any(claim => claim.Topic == "business rules" && claim.Kind == "missing context"), Is.True);
        });
    }
}
