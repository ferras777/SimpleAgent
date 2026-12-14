using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls;
using SimpleAgent.Models.Time;

namespace SealBot.Answers;

/// <summary>Local time in the first city and the locations to compare.</summary>
/// <param name="Title">Name of the shared event or conversion.</param>
/// <param name="Local">Source timestamp in ISO format.</param>
/// <param name="Cities">Source city followed by the destinations.</param>
internal sealed record Clocks(string Title, string Local, City[] Cities) : IWidgetData
{
    internal bool IsValid => WidgetParser.IsLabel(Title) && WidgetParser.IsLabel(Local)
        && Cities is { Length: >= MIN_CITIES and <= MAX_CITIES }
        && Cities.All(city => city is not null && WidgetParser.IsLabel(city.Label) && WidgetParser.IsLabel(city.Zone));

    private const int MIN_CITIES = 2;
    private const int MAX_CITIES = 6;
}
