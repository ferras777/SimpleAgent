namespace SimpleAgent.Logic;

/// <summary>Defines the additional consent required before executing a tool.</summary>
public enum ToolPermission
{
    /// <summary>Keeps all existing task and server restrictions.</summary>
    Allow,
    /// <summary>Requires a new user decision for each call.</summary>
    RequireApproval,
    /// <summary>Removes the operation from the turn.</summary>
    Deny
}
