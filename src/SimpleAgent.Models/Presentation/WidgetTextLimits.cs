namespace SimpleAgent.Models.Runs;

/// <summary>Character limits shared by desktop instructions and widget validation.</summary>
public static class WidgetTextLimits
{
    /// <summary>Maximum length of a desktop widget JSON block.</summary>
    public const int BLOCK = 4096;
    /// <summary>Default length of a single-line widget string.</summary>
    public const int LABEL = 120;
    /// <summary>Maximum length of a game recommendation or rule.</summary>
    public const int GAME_DESCRIPTION = 360;
    /// <summary>Maximum length of an individual news summary.</summary>
    public const int NEWS_SUMMARY = 360;
    /// <summary>Maximum length of a holiday greeting.</summary>
    public const int HOLIDAY_MESSAGE = 720;
    /// <summary>Maximum length of a street address in a directory or opening hours card.</summary>
    public const int ADDRESS = 240;
    /// <summary>Maximum length of one instruction in a recipe or procedure.</summary>
    public const int STEP = 240;
    /// <summary>Maximum length of a sports score or other key figure.</summary>
    public const int SPORTS_RESULT = 32;
    /// <summary>Maximum length of the summary on a sports card.</summary>
    public const int SPORTS_SUMMARY = 480;
}
