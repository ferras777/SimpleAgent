using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls;
using SimpleAgent.Models.Time;

namespace SealBot.Answers;

/// <summary>Shows one resolved instant in several time zones, including local calendar changes.</summary>
internal partial class ClocksCard : UserControl
{
    private ClocksCard(string title, CityTime[] times)
    {
        InitializeComponent();
        Heading.Text = title;
        Cities.ItemsSource = times;
        AutomationProperties.SetName(this, title + Environment.NewLine + string.Join(Environment.NewLine,
            times.Select(item => $"{item.Label} · {item.Date} {item.Time} · {item.Offset} ({item.Zone})")));
    }

    internal static ClocksCard? Create(Clocks clocks)
    {
        try
        {
            var instant = ZonedMoment.Resolve(clocks.Local, clocks.Cities[0].Zone);
            var times = clocks.Cities.Select(city => new CityTime(city.Label, city.Zone,
                instant.InZone(city.Zone).Value)).ToArray();
            return new ClocksCard(clocks.Title, times);
        }
        catch (FormatException)
        {
            // Missing or ambiguous source times must not be silently shifted.
            return null;
        }
    }
}
