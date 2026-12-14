using System.Text.Json;
using System.Text.Json.Serialization;
using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Accepts a small set of typed data blocks. Unknown or invalid blocks stay readable as code.</summary>
internal static class WidgetParser
{
    internal static (string Tag, IWidgetData Data)? Parse(string? kind, string content, DesktopTopic topic = DesktopTopic.Default)
    {
        if (content.Length > MAX_WIDGET_LENGTH)
        {
            return null;
        }

        try
        {
            string? tag = kind?.Trim().ToLowerInvariant();
            if (topic != DesktopTopic.Default && tag is null or "" or "json")
            {
                tag = topic.WidgetTag();
            }
            if (tag == "sports")
            {
                tag = SportsTag(content);
            }
            return tag switch
            {
                "weather" when Read<Weather>(content) is { IsValid: true } data => (tag, data),
                "sports" when Read<SportsBrief>(content) is { IsValid: true } data => (tag, data),
                "games" when Read<GameGuide>(content) is { IsValid: true } data => (tag, data),
                "news" when Read<NewsDigest>(content) is { IsValid: true } data => (tag, data),
                "newyear" when Read<HolidayGreeting>(content) is { IsValid: true } data => (tag, data),
                "christmas" when Read<HolidayGreeting>(content) is { IsValid: true } data => (tag, data),
                "list" when Read<ReferenceList>(content) is { IsValid: true } data => (tag, data),
                "address" when Read<PlaceDirectory>(content) is { IsValid: true } data => (tag, data),
                "hours" when Read<OpeningHours>(content) is { IsValid: true } data => (tag, data),
                "recipe" when Read<Recipe>(content) is { IsValid: true } data => (tag, data),
                "steps" when Read<Procedure>(content) is { IsValid: true } data => (tag, data),
                "result" when Read<Calculation>(content) is { IsValid: true } data => (tag, data),
                "bars" when Read<Comparison>(content) is { IsValid: true } data => (tag, data),
                "unsolved" when Read<Unsolved>(content) is { IsValid: true } data => (tag, data),
                "timeline" when Read<Timeline>(content) is { IsValid: true } data => (tag, data),
                "checklist" when Read<Checklist>(content) is { IsValid: true } data => (tag, data),
                "clocks" when Read<Clocks>(content) is { IsValid: true } data => (tag, data),
                "trend" when Read<Trend>(content) is { IsValid: true } data => (tag, data),
                "tradeoffs" when Read<Tradeoffs>(content) is { IsValid: true } data => (tag, data),
                _ => null
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string SportsTag(string content)
    {
        using var document = JsonDocument.Parse(content);
        return document.RootElement.ValueKind == JsonValueKind.Object &&
            document.RootElement.TryGetProperty("events", out _) ? "timeline" : "sports";
    }

    internal static bool IsLabel(string? text) => IsSingleLine(text, MAX_LABEL_LENGTH);

    internal static bool IsSingleLine(string? text, int limit) => !string.IsNullOrWhiteSpace(text) &&
        text.Length <= limit && !text.Any(char.IsControl);

    private static T? Read<T>(string content) => JsonSerializer.Deserialize<T>(content, _json);

    private const int MAX_WIDGET_LENGTH = 4096;
    private const int MAX_LABEL_LENGTH = 120;
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = 5, AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
}
