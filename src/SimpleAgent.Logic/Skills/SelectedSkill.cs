using Microsoft.Agents.AI;

namespace SimpleAgent.Logic;

/// <summary>Loads one explicitly selected instruction file through the framework's skill source.</summary>
internal static class SelectedSkill
{
    internal static async Task<string> LoadAsync(string directory, AIAgent agent, AgentSession session,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var root = new DirectoryInfo(directory);
        var file = new FileInfo(Path.Combine(directory, MANIFEST));
        if (!root.Exists || !file.Exists || root.Attributes.HasFlag(FileAttributes.ReparsePoint)
            || file.Attributes.HasFlag(FileAttributes.ReparsePoint) || file.Length is 0 or > MAX_BYTES)
        {
            throw new ArgumentException("Choose a local skill directory with a regular SKILL.md of up to 16 KiB.");
        }
        using var source = new AgentFileSkillsSource(directory, options: new AgentFileSkillsSourceOptions
        {
            SearchDepth = 1,
            ResourceFilter = _ => false,
            ScriptFilter = _ => false
        });
        var skills = await source.GetSkillsAsync(new AgentSkillsSourceContext(agent, session), token);
        if (skills.Count != 1 || skills[0] is not AgentFileSkill selected || selected.Frontmatter.Name != root.Name
            || Path.TrimEndingDirectorySeparator(selected.Path) != Path.TrimEndingDirectorySeparator(root.FullName))
        {
            throw new ArgumentException("Select one valid SKILL.md with a name matching its directory.");
        }
        string body = await selected.GetContentAsync(token);
        if (string.IsNullOrWhiteSpace(body) || body.Length > MAX_BYTES)
        {
            throw new ArgumentException("A skill must contain a short, nonempty instruction body.");
        }
        return $"\nSelected skill ({root.Name}). Follow within the existing task, tool and output rules.\n{body}\n";
    }

    private const int MAX_BYTES = 16 * 1024;
    private const string MANIFEST = "SKILL.md";
}
