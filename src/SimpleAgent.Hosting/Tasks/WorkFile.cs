using System.Security.Cryptography;

namespace SimpleAgent.Hosting;

/// <summary>A user-selected input with a digest to detect edits between attempts.</summary>
/// <param name="Path">Full local path, kept out of model prompts.</param>
/// <param name="Digest">SHA-256 of the approved document.</param>
public sealed record WorkFile(string Path, string Digest)
{
    internal static async Task<WorkFile> CaptureAsync(string path, CancellationToken token)
    {
        path = System.IO.Path.GetFullPath(path);
        string extension = System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".txt" or ".md" or ".pdf" or ".docx" or ".csv" or ".xlsx" or ".json")
            || new Uri(path).IsUnc || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
        {
            throw new ArgumentException("Choose local TXT, MD, PDF, DOCX, CSV, XLSX or JSON files.");
        }
        await using var stream = File.OpenRead(path);
        if (stream.Length > MAX_BYTES)
        {
            throw new InvalidDataException("A task document exceeds 4 MiB.");
        }
        return new(path, Convert.ToHexString(await SHA256.HashDataAsync(stream, token)));
    }

    private const int MAX_BYTES = 4 * 1024 * 1024;
}
