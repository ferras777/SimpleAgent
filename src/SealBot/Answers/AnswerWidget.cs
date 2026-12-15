using System.Windows;
using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>Constructs native cards from validated answer blocks.</summary>
internal static class AnswerWidget
{
    internal static FrameworkElement? Parse(string? kind, string content, DesktopTopic topic = DesktopTopic.Default) =>
        WidgetParser.Parse(kind, content, topic) switch
        {
            (_, Weather weather) =>
                new WeatherCard(weather),
            (_, SportsBrief sports) =>
                new SportsCard(sports),
            (_, GameGuide guide) =>
                new IllustratedCard(DesktopTopic.Games, guide.Title, guide.Games),
            (_, NewsDigest digest) =>
                new IllustratedCard(DesktopTopic.News, digest.Title, digest.Stories),
            ("newyear", HolidayGreeting greeting) =>
                Greeting(greeting, DesktopTopic.NewYear),
            ("christmas", HolidayGreeting greeting) =>
                Greeting(greeting, DesktopTopic.Christmas),
            (_, ReferenceList list) =>
                new IllustratedCard(DesktopTopic.List, list.Title, NumberedItem.From(list.Items)),
            (_, PlaceDirectory directory) =>
                new IllustratedCard(DesktopTopic.Address, directory.Title, directory.Places),
            (_, OpeningHours hours) =>
                new IllustratedCard(DesktopTopic.Hours, hours.Title, hours.Schedule, hours.Address),
            (_, Recipe recipe) =>
                new IllustratedCard(DesktopTopic.Recipe, recipe.Title, recipe.Rows, recipe.Info),
            (_, Procedure procedure) =>
                new IllustratedCard(DesktopTopic.Steps, procedure.Title, NumberedItem.From(procedure.Steps)),
            (_, Calculation result) =>
                new NumericCard(result),
            (_, Comparison chart) =>
                new NumericCard(chart),
            (_, Unsolved issue) =>
                new UnsolvedCard(issue),
            (_, Timeline timeline) =>
                new TimelineCard(timeline),
            (_, Checklist checklist) =>
                new ChecklistCard(checklist),
            (_, Clocks clocks) =>
                ClocksCard.Create(clocks),
            (_, Trend trend) =>
                new TrendCard(trend),
            (_, Tradeoffs tradeoffs) =>
                new TradeoffsCard(tradeoffs),
            _ => null
        };

    private static IllustratedCard Greeting(HolidayGreeting greeting, DesktopTopic topic) =>
        new(topic, greeting.Title, (greeting.Ideas ?? []).Select(idea => new HolidayIdea(idea)), greeting.Message);
}
