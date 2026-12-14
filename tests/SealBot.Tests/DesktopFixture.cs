namespace SealBot.Tests;

internal sealed class DesktopFixture : IDesktopActions
{
    public string[] PickFiles() => Files;
    public string? PickConfiguration() => Path;
    public void ToggleTheme() => IsDark = !IsDark;
    public bool IsDark { get; private set; }
    internal string[] Files { get; set; } = [];
    internal string? Path { get; set; }
}
