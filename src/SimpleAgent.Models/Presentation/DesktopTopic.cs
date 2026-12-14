using System.Text.RegularExpressions;

namespace SimpleAgent.Models.Runs;

/// <summary>Identifies a preferred presentation for a desktop answer.</summary>
public enum DesktopTopic
{
    /// <summary>Leave presentation to the requested or inferred answer format.</summary>
    Default,
    /// <summary>Show a forecast or current conditions with the weather presenter.</summary>
    Weather,
    /// <summary>Show a sporting event or explanation with the athlete.</summary>
    Sports,
    /// <summary>Show game recommendations or rules with the gamer.</summary>
    Games,
    /// <summary>Show a dated digest with sources.</summary>
    News,
    /// <summary>Show a New Year greeting or celebration idea.</summary>
    NewYear,
    /// <summary>Show a Christmas greeting or tradition.</summary>
    Christmas,
    /// <summary>Show a numbered reference list without checkboxes.</summary>
    List,
    /// <summary>Show one or more physical locations.</summary>
    Address,
    /// <summary>Show opening times, closures and exceptions for a specific place.</summary>
    Hours,
    /// <summary>Show a recipe with ingredients and preparation steps.</summary>
    Recipe,
    /// <summary>Show a short procedure in order.</summary>
    Steps
}
