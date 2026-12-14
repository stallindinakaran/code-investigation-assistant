using System.Text.Json;

namespace CodeInvestigationAssistant.Application.Features.Standards;

internal sealed class StandardsCatalog
{
    #region Member Variables

    /// <summary>Represents the <see cref="Dictionary{TKey,TValue}"/> that indexes the packaged rules.</summary>
    private readonly Dictionary<string, CatalogRule> _rules;

    #endregion

    #region Constructors

    /// <param name="source">The <see cref="Stream"/> that represents the canonical catalog.</param>
    public StandardsCatalog(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        using var document = JsonDocument.Parse(source);
        Version = document.RootElement.GetProperty("version").GetString() ?? throw new InvalidDataException("Missing standards version.");
        if (!System.Version.TryParse(Version, out _))
            throw new InvalidDataException("Invalid standards version.");
        _rules = document.RootElement.GetProperty("rules")
            .Deserialize<CatalogRule[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!
            .ToDictionary(rule => rule.Id, StringComparer.Ordinal);
        if (_rules.Count == 0 || _rules.Values.Any(rule => string.IsNullOrWhiteSpace(rule.Id) ||
            rule.Requirement is not ("advisory" or "mandatory") || string.IsNullOrWhiteSpace(rule.Description)))
            throw new InvalidDataException("Invalid rule metadata.");
    }

    #endregion

    public string Version { get; }

    #region Rule Selection Methods

    /// <summary>Represents the method that selects approved rules supported by the baseline evidence checks.</summary>
    public IEnumerable<CatalogRule> Select(IEnumerable<string> paths)
    {
        var available = paths.ToArray();
        var eligible = new List<string>();
        if (available.Any(IsCSharp))
            eligible.AddRange(["CS-003", "CS-004", "CS-005", "CS-007"]);
        foreach (var id in eligible)
            if (_rules.TryGetValue(id, out var rule) && rule.Provenance == "directly-sourced")
                yield return rule;
    }

    /// <summary>Represents the method that retrieves an approved directly sourced C# convention.</summary>
    internal CatalogRule? GetDirectCSharpRule(string id) =>
        _rules.TryGetValue(id, out var rule) && rule.Category == "csharp" && rule.Provenance == "directly-sourced" ? rule : null;

    /// <summary>Represents the method that checks whether available evidence permits an assessment.</summary>
    public CatalogRule? Verify(string ruleId, string path, string excerpt)
    {
        var rule = Select([path]).SingleOrDefault(rule => rule.Id == ruleId);
        if (rule is null)
            return null;
        var lines = excerpt.Split('\n');
        var supported = ruleId switch
        {
            "CS-003" => lines.Length > 40 && excerpt.Contains('(') && excerpt.Contains('{'),
            "CS-004" => lines.Any(line => line.Length > 160),
            "CS-005" => excerpt.Contains(".GetAwaiter().GetResult()", StringComparison.Ordinal) ||
                        excerpt.Contains(".Wait()", StringComparison.Ordinal),
            "CS-007" => excerpt.Contains("Console.WriteLine(", StringComparison.Ordinal) ||
                        excerpt.Contains("Console.Error.", StringComparison.Ordinal),
            _ => false
        };
        return supported ? rule : null;
    }

    /// <summary>Represents the method that identifies C# source paths.</summary>
    private static bool IsCSharp(string path) => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

    #endregion
}
