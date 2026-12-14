using System.Globalization;
using System.Text.RegularExpressions;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal static partial class ProjectEvidence
{
    #region Evidence Methods

    /// <summary>Represents the method that extracts narrow project declarations from verified source excerpts.</summary>
    internal static IEnumerable<ReportClaim> Describe(IEnumerable<Evidence> verified)
    {
        foreach (var item in verified)
        {
            if (item.Path.Split('/').Any(segment => segment.Equals("tests", StringComparison.OrdinalIgnoreCase) ||
                segment.Equals("test", StringComparison.OrdinalIgnoreCase) || segment.Equals("samples", StringComparison.OrdinalIgnoreCase) ||
                segment.Equals("examples", StringComparison.OrdinalIgnoreCase)))
                continue;

            if (item.Path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || item.Path.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var claim in DescribeProject(item))
                    yield return claim;
            }

            if (item.Path.EndsWith("/UploadPolicy.cs", StringComparison.OrdinalIgnoreCase) ||
                item.Path.Equals("UploadPolicy.cs", StringComparison.OrdinalIgnoreCase))
            {
                var limits = DescribeUploadLimits(item.Excerpt).Distinct().ToArray();
                if (limits.Length > 0)
                    yield return new ReportClaim("business rules", "observation",
                        $"The upload policy declares limits of {string.Join(", ", limits)}.", item.Id);
            }

            if (item.Path.EndsWith("/Program.cs", StringComparison.OrdinalIgnoreCase) ||
                item.Path.Equals("Program.cs", StringComparison.OrdinalIgnoreCase))
            {
                var lines = item.Excerpt.Split('\n').Select(line => line.Trim()).ToArray();
                if (lines.Contains("var builder = WebApplication.CreateBuilder(args);") && lines.Contains("var app = builder.Build();"))
                    yield return new ReportClaim("flow", "observation", "The entry point creates an ASP.NET Core application builder and builds the host.", item.Id);

                var registrations = lines.Where(line => line.StartsWith("builder.Services.", StringComparison.Ordinal))
                    .Where(line => line.EndsWith(';')).Take(3).ToArray();
                if (registrations.Length != 0)
                    yield return new ReportClaim("flow", "observation", $"Startup configures services: {string.Join(" ", registrations)}", item.Id);
            }
        }
    }

    /// <summary>Represents the method that reports SDK and package declarations visible in a project excerpt.</summary>
    private static IEnumerable<ReportClaim> DescribeProject(Evidence item)
    {
        foreach (var line in item.Excerpt.Split('\n'))
        {
            var sdk = ProjectSdk().Match(line);
            if (sdk.Success)
                yield return new ReportClaim("dependencies", "observation", $"The project declares the {sdk.Groups[1].Value} SDK.", item.Id);
            foreach (Match package in PackageReference().Matches(line))
            {
                var version = package.Groups[2].Success ? $" (version {package.Groups[2].Value})" : "";
                yield return new ReportClaim("dependencies", "observation", $"The project declares a package reference to {package.Groups[1].Value}{version}.", item.Id);
            }
        }
    }

    /// <summary>Represents the method that reports numeric upload constants without assuming enforcement.</summary>
    private static IEnumerable<string> DescribeUploadLimits(string excerpt)
    {
        foreach (var line in excerpt.Split('\n'))
        {
            var declaration = UploadLimit().Match(line);
            if (!declaration.Success ||
                !int.TryParse(declaration.Groups[2].Value.Replace("_", ""), NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
                continue;

            var number = amount.ToString("N0", CultureInfo.InvariantCulture);
            yield return declaration.Groups[1].Value switch
            {
                "MaxFiles" => $"{number} files",
                "MaxBytesPerFile" => $"{number} bytes per file",
                "MaxTotalBytes" => $"{number} total bytes",
                _ => $"{number} total lines"
            };
        }
    }

    /// <summary>Represents the method that recognizes literal C# upload limit declarations.</summary>
    [GeneratedRegex(@"^\s*(?:(?:public|private|internal|protected)\s+)?const\s+int\s+(MaxFiles|MaxBytesPerFile|MaxTotalBytes|MaxTotalLines)\s*=\s*([0-9][0-9_]*)\s*;")]
    private static partial Regex UploadLimit();

    /// <summary>Represents the method that recognizes a project SDK declaration.</summary>
    [GeneratedRegex("^\\s*<Project\\s+Sdk=\"([A-Za-z0-9_.-]+)\"")]
    private static partial Regex ProjectSdk();

    /// <summary>Represents the method that recognizes a package reference at the start of a declaration line.</summary>
    [GeneratedRegex("^\\s*(?:<ItemGroup>\\s*)?<PackageReference\\s+Include=\"([A-Za-z0-9_.-]+)\"(?:\\s+Version=\"([A-Za-z0-9_.+-]+)\")?[^<>]*/>")]
    private static partial Regex PackageReference();

    #endregion
}
