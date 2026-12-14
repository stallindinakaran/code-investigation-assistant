using System.Text.RegularExpressions;
using CodeInvestigationAssistant.Application.Features.Standards;
using CodeInvestigationAssistant.Application.Features.Uploads;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal static partial class StandardsFollowUp
{
    #region Assessment Methods

    /// <summary>Represents the method that identifies questions about coding standards and coverage.</summary>
    internal static bool Applies(string? question) => question is not null &&
        (Regex.IsMatch(question, @"\bstandards?\b", RegexOptions.IgnoreCase) ||
         Regex.IsMatch(question, @"\b(?:complian\w*|conventions?|rule)\b", RegexOptions.IgnoreCase));

    /// <summary>Represents the method that assesses visible C# declarations without claiming whole-project compliance.</summary>
    internal static IEnumerable<ValidatedFinding> Check(SourceSnapshot snapshot, IEnumerable<Evidence> evidence, StandardsCatalog catalog)
    {
        foreach (var item in evidence.Where(item => item.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            var file = snapshot.Files[item.Path];
            var lines = item.Excerpt.Split('\n');
            var coversFile = item.Start == 1 && file.Lines.Skip(item.End).All(string.IsNullOrWhiteSpace);
            for (var index = 1; index < lines.Length; index++)
            {
                var method = PublicMethodDeclaration().Match(lines[index]);
                if (!method.Success || !PrecedingSourceIsVisible(lines, index))
                    continue;

                var name = method.Groups[2].Value;
                var parameters = method.Groups[3].Value;
                var context = new List<(string Rule, string Impact, string Change)>
                {
                    ("CS-011", $"`{name}` has no visible XML method summary.",
                        "Add a summary beginning with “Represents the method that” and describe the method’s behavior.")
                };
                if (parameters.Length > 0)
                    context.Add(("CS-012", $"`{name}` has no visible XML parameter descriptions.",
                        "Add a <param> entry for each parameter using the catalog’s type-reference pattern."));
                if (method.Groups[1].Value != "void")
                    context.Add(("CS-013", $"`{name}` has no visible return-value description.",
                        "Add a <returns> entry that explains what the returned value represents."));

                foreach (var gap in context)
                    if (catalog.GetDirectCSharpRule(gap.Rule) is { } rule)
                        yield return new ValidatedFinding(rule.Id, catalog.Version, rule.Requirement, "standards deviation", "low", item,
                            gap.Impact, gap.Change, null);
            }

            if (coversFile && lines.Count(line => PublicMethodDeclaration().IsMatch(line)) > 1 &&
                !lines.Any(line => line.TrimStart().StartsWith("#region ", StringComparison.Ordinal)) &&
                catalog.GetDirectCSharpRule("CS-011") is { } regionRule)
                yield return new ValidatedFinding(regionRule.Id, catalog.Version, regionRule.Requirement, "standards deviation", "low", item,
                    "The file contains multiple public methods and no functional region.", "Group related methods under a functional #region.", null);
        }
    }

    /// <summary>Represents the method that distinguishes an undocumented declaration from a clipped or attributed declaration.</summary>
    private static bool PrecedingSourceIsVisible(string[] lines, int index)
    {
        var previous = index - 1;
        while (previous >= 0 && string.IsNullOrWhiteSpace(lines[previous]))
            previous--;
        if (previous < 0)
            return false;
        var line = lines[previous].Trim();
        return line is "{" or "}" || (line.EndsWith(';') && !line.StartsWith("//", StringComparison.Ordinal));
    }

    /// <summary>Represents the method that recognizes an unambiguous public method declaration.</summary>
    [GeneratedRegex(@"^\s*public\s+(?>(?:(?:static|async|virtual|override|sealed|abstract|extern|unsafe|new|partial)\s+)*)(?!(?:class|record|struct|interface|enum|delegate)\b)([\w<>?.\[\]]+)\s+([A-Za-z_]\w*)\s*\(([^()]*)\)\s*(?:\{|$|=>)")]
    private static partial Regex PublicMethodDeclaration();

    #endregion
}
