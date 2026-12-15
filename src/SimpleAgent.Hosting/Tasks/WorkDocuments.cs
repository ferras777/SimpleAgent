using System.Text.RegularExpressions;

namespace SimpleAgent.Hosting;

/// <summary>Resolves plan references against the approved file list without opening arbitrary paths.</summary>
internal static class WorkDocuments
{
    internal static string? Binding(WorkItem item, string step)
    {
        string text = WorkGraph.Concurrent(step) ? step[WorkGraph.PREFIX.Length..].TrimStart() : step.TrimStart();
        if (!text.StartsWith(PREFIX, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        foreach (var name in Names(item))
        {
            string tag = $"{PREFIX}{name}] ";
            if (text.StartsWith(tag, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(text[tag.Length..]))
            {
                return name;
            }
        }
        throw new InvalidDataException("Use [file:filename] followed by a step and an approved filename.");
    }

    internal static IEnumerable<string> Names(WorkItem item) =>
        item.Files.Select(file => Path.GetFileName(file.Path));

    internal static IEnumerable<string> Mentioned(WorkItem item, string text) => Names(item).Where(name =>
        Regex.IsMatch(text, $@"(?<![\w.-]){Regex.Escape(name)}(?![\w-]|\.\w)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

    internal static string? Preferred(WorkItem item, string step)
    {
        var names = Mentioned(item, step).ToArray();
        return names.Length == 1 ? names[0] : null;
    }

    internal static string[] Required(WorkItem item, int index)
    {
        if (index + 1 < item.Steps.Length)
        {
            return Binding(item, item.Steps[index]) is { } bound ? [bound] : [];
        }
        var assigned = item.Steps.Select(step => Binding(item, step)).OfType<string>();
        return [.. assigned.Concat(Mentioned(item, item.Goal)).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private const string PREFIX = "[file:";
}
