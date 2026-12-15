using System.Text.RegularExpressions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Logic;

/// <summary>Ranks registered functions for one turn without using the model or changing approval policies.</summary>
internal static class ExternalToolSelection
{
    internal static AgentTask Select(AgentTask task, int limit, ToolContinuation? previous)
    {
        var query = Terms(task.Question);
        var retry = previous?.Outputs.Where(item => item.Error is not null).Select(item => item.Call.Name)
            .ToHashSet(StringComparer.Ordinal);
        var names = task.ExternalTools.Values
            .OrderByDescending(tool => retry?.Contains(tool.Name) == true)
            .ThenByDescending(tool => task.Question.Contains(tool.Name, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(tool => Terms(tool.Name).Count(query.Contains))
            .ThenByDescending(tool => Terms(tool.Description).Count(query.Contains))
            .ThenBy(tool => tool.Name, StringComparer.Ordinal)
            .Take(limit).Select(tool => tool.Name);
        return task.RestrictExternalTools(names);
    }

    private static HashSet<string> Terms(string text) => _terms.Matches(text).Select(match => match.Value)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex _terms = new(@"[\p{L}\p{N}]+", RegexOptions.NonBacktracking);
}
