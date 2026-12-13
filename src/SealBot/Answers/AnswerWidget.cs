using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Accepts a small set of typed data blocks. Unknown or invalid blocks stay readable as code.</summary>
internal static class AnswerWidget
{
    internal static FrameworkElement? Parse(string? kind, string content, DesktopTopic topic = DesktopTopic.Default)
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
                "weather" when Read<Weather>(content) is { IsValid: true } weather => new WeatherCard(weather),
                "sports" when Read<SportsBrief>(content) is { IsValid: true } sports => new SportsCard(sports),
                "games" when Read<GameGuide>(content) is { IsValid: true } guide =>
                    new IllustratedCard(DesktopTopic.Games, guide.Title, guide.Games),
                "news" when Read<NewsDigest>(content) is { IsValid: true } digest =>
                    new IllustratedCard(DesktopTopic.News, digest.Title, digest.Stories),
                "newyear" when Read<HolidayGreeting>(content) is { IsValid: true } greeting =>
                    greeting.Create(DesktopTopic.NewYear),
                "christmas" when Read<HolidayGreeting>(content) is { IsValid: true } greeting =>
                    greeting.Create(DesktopTopic.Christmas),
                "list" when Read<ReferenceList>(content) is { IsValid: true } list =>
                    new IllustratedCard(DesktopTopic.List, list.Title, NumberedItem.From(list.Items)),
                "address" when Read<PlaceDirectory>(content) is { IsValid: true } directory =>
                    new IllustratedCard(DesktopTopic.Address, directory.Title, directory.Places),
                "hours" when Read<OpeningHours>(content) is { IsValid: true } hours =>
                    new IllustratedCard(DesktopTopic.Hours, hours.Title, hours.Schedule, hours.Address),
                "recipe" when Read<Recipe>(content) is { IsValid: true } recipe =>
                    new IllustratedCard(DesktopTopic.Recipe, recipe.Title, recipe.Rows, recipe.Info),
                "steps" when Read<Procedure>(content) is { IsValid: true } procedure =>
                    new IllustratedCard(DesktopTopic.Steps, procedure.Title, NumberedItem.From(procedure.Steps)),
                "result" when Read<Calculation>(content) is { IsValid: true } result => new NumericCard(result),
                "bars" when Read<Comparison>(content) is { IsValid: true } chart => new NumericCard(chart),
                "unsolved" when Read<Unsolved>(content) is { IsValid: true } issue => new UnsolvedCard(issue),
                "timeline" when Read<Timeline>(content) is { IsValid: true } timeline => new TimelineCard(timeline),
                "checklist" when Read<Checklist>(content) is { IsValid: true } checklist => new ChecklistCard(checklist),
                "clocks" when Read<Clocks>(content) is { IsValid: true } clocks => ClocksCard.Create(clocks),
                "trend" when Read<Trend>(content) is { IsValid: true } trend => new TrendCard(trend),
                "tradeoffs" when Read<Tradeoffs>(content) is { IsValid: true } tradeoffs => new TradeoffsCard(tradeoffs),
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
