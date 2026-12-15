using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Defines host-wide tool restrictions applied after the task selects its capabilities.</summary>
public sealed class AgentPolicies
{
    /// <summary>Gets the hosted search policy. Hosted calls cannot pause for interactive review.</summary>
    public ToolPermission WebSearch { get; init; }

    /// <summary>Gets the policy for public web readers and entity lookups.</summary>
    public ToolPermission WebRead { get; init; }

    /// <summary>Gets the policy for tool access to documents and attachments.</summary>
    public ToolPermission FileRead { get; init; }

    /// <summary>Gets the policy for publishing a report.</summary>
    public ToolPermission FileWrite { get; init; }

    /// <summary>Gets the minimum policy for externally registered functions.</summary>
    public ToolPermission ExternalMcp { get; init; }

    /// <summary>Gets the optional total limit on hosted and local tool dispatches per task.</summary>
    public int? MaxToolCalls { get; init; }

    internal bool IsValid => MaxToolCalls is null or > 0 && Enum.IsDefined(WebSearch)
        && Enum.IsDefined(WebRead) && Enum.IsDefined(FileRead) && Enum.IsDefined(FileWrite)
        && Enum.IsDefined(ExternalMcp);

    internal ToolPermission Permission(AgentTask task, string name)
    {
        if (task.ExternalTools.TryGetValue(name, out var binding))
        {
            return binding.RequiresApproval && ExternalMcp == ToolPermission.Allow
                ? ToolPermission.RequireApproval : ExternalMcp;
        }
        return name switch
        {
            ToolNames.WEB => WebSearch == ToolPermission.Allow ? WebSearch : ToolPermission.Deny,
            ToolNames.WRITE_REPORT => FileWrite,
            ToolNames.OPEN_DOCUMENT or ToolNames.READ_WEB_PAGE or ToolNames.INTERACT_WEB_PAGE
                or ToolNames.READ_ARCHIVED_PAGE or ToolNames.ENTITY_LOOKUP or ToolNames.ENTITY_PATH => WebRead,
            ToolNames.CALCULATOR or ToolNames.DATE_MATH or ToolNames.UNIT_CONVERT or ToolNames.ASK_USER =>
                ToolPermission.Allow,
            _ => FileRead
        };
    }
}
