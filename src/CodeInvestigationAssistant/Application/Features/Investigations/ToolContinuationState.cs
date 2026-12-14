namespace CodeInvestigationAssistant.Application.Features.Investigations;

internal sealed class ToolContinuationState
{
    #region Member Variables

    /// <summary>Represents the <see cref="Dictionary{TKey,TValue}"/> that binds continuations to tool and query.</summary>
    private readonly Dictionary<Guid, (string Tool, string? Query, int Offset)> _entries = [];

    #endregion

    #region Continuation Methods

    /// <summary>Represents the method that issues an opaque continuation for this run.</summary>
    public Guid Issue(string tool, string? query, int offset)
    {
        var token = Guid.NewGuid();
        _entries.Add(token, (tool, query, offset));
        return token;
    }

    /// <summary>Represents the method that validates a continuation against the operation that issued it.</summary>
    public int Resolve(Guid token, string tool, string? query)
    {
        if (!_entries.TryGetValue(token, out var value) || value.Tool != tool || value.Query != query)
            throw new FormatException();
        return value.Offset;
    }

    #endregion
}
