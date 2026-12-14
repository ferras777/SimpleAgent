namespace SealBot;

/// <summary>Identifies one attachment by its full path while displaying its short name.</summary>
/// <param name="Path">The selected local file.</param>
internal sealed record AttachmentChip(string Path)
{
    public string Label => System.IO.Path.GetFileName(Path) + "   ×";
    public string Hint => "Remove " + Path;
}
