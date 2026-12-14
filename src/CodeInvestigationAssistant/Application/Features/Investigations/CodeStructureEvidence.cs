using System.Text.RegularExpressions;

namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal static partial class CodeStructureEvidence
{
    #region Evidence Methods

    /// <summary>Represents the method that describes literal C# guards, calculations and constructor dependencies.</summary>
    internal static IEnumerable<ReportClaim> Describe(Evidence evidence)
    {
        if (!evidence.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            yield break;

        var lines = evidence.Excerpt.Split('\n');
        var type = lines.Select(line => ClassDeclaration().Match(line)).FirstOrDefault(match => match.Success);
        if (type is not null)
        {
            var methods = lines.Select(line => PublicMethod().Match(line))
                .Where(match => match.Success && match.Groups[1].Value != type.Groups[1].Value)
                .Select(match => match.Groups[1].Value).Distinct().Take(4).ToArray();
            if (methods.Length > 0)
                yield return Claim("purpose", $"The excerpt defines {type.Groups[1].Value} with public operations {string.Join(", ", methods)}.", evidence);

            var dependencies = type.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(parameter => ConstructorParameter().Match(parameter))
                .Where(parameter => parameter.Success && char.IsUpper(parameter.Groups[1].Value[0]))
                .Select(parameter => parameter.Groups[1].Value).Distinct().Take(4).ToArray();
            if (dependencies.Length > 0)
                yield return Claim("dependencies",
                    $"{type.Groups[1].Value}'s constructor accepts {string.Join(", ", dependencies)}.", evidence);
        }

        foreach (var line in lines)
        {
            var check = Guard().Match(line);
            if (check.Success)
                yield return Claim("business rules", $"When `{check.Groups[1].Value}`, the code throws `{check.Groups[2].Value}`.", evidence);

            var product = Product().Match(line);
            if (product.Success)
                yield return Claim("business rules", $"`{product.Groups[1].Value}` is calculated as `{product.Groups[2].Value} * {product.Groups[3].Value}`.", evidence);

            var multiplier = ConditionalMultiplier().Match(line);
            if (multiplier.Success)
                yield return Claim("business rules",
                    $"When `{multiplier.Groups[1].Value}` is true, the code multiplies `{multiplier.Groups[2].Value}` by `{multiplier.Groups[3].Value}`.", evidence);

            var save = SaveCall().Match(line);
            if (save.Success)
                yield return Claim("flow", $"The code calls `{save.Groups[1].Value}.Save({save.Groups[2].Value})` to request persistence.", evidence);
        }
    }

    /// <summary>Represents the method that attaches an observed source fact to its verified excerpt.</summary>
    private static ReportClaim Claim(string topic, string text, Evidence evidence) => new(topic, "observation", text, evidence.Id);

    [GeneratedRegex(@"^\s*(?:public\s+)?(?:(?:sealed|partial|abstract)\s+)*class\s+([A-Za-z_]\w*)(?:\(([^()]*)\))?")]
    private static partial Regex ClassDeclaration();

    [GeneratedRegex(@"^\s*public\s+(?:(?:static|async|virtual|override|sealed)\s+)*[\w<>?,.\[\]]+\s+([A-Za-z_]\w*)\s*\(")]
    private static partial Regex PublicMethod();

    [GeneratedRegex(@"^([A-Za-z_]\w*)\s+[A-Za-z_]\w*$")]
    private static partial Regex ConstructorParameter();

    [GeneratedRegex(@"^\s*if\s*\((.+)\)\s+throw\s+new\s+([A-Za-z_]\w*)\(")]
    private static partial Regex Guard();

    [GeneratedRegex(@"^\s*(?:decimal|double|float|int|var)\s+([A-Za-z_]\w*)\s*=\s*([A-Za-z_]\w*)\s*\*\s*([0-9][0-9_.]*[mMdDfF]?)\s*;")]
    private static partial Regex Product();

    [GeneratedRegex(@"^\s*if\s*\(([A-Za-z_]\w*)\)\s+([A-Za-z_]\w*)\s*\*=\s*([0-9][0-9_.]*[mMdDfF]?)\s*;")]
    private static partial Regex ConditionalMultiplier();

    [GeneratedRegex(@"^\s*([A-Za-z_]\w*)\.Save\(([A-Za-z_\w, ]+)\)\s*;")]
    private static partial Regex SaveCall();

    #endregion
}
