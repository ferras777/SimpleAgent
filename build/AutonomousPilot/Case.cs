namespace AutonomousPilot;

/// <summary>Two independent lookups with a separately authored final answer and two exact source lines.</summary>
/// <param name="Id">Stable case name for the report.</param>
/// <param name="Question">The decision or arithmetic requested of the agent.</param>
/// <param name="West">First set of records.</param>
/// <param name="East">Second set of records.</param>
/// <param name="Expected">The reference answer, withheld from the model.</param>
/// <param name="WestLine">The decisive line in the first file.</param>
/// <param name="EastLine">The decisive line in the second file.</param>
internal sealed record Case(string Id, string Question, string West, string East, string Expected,
    string WestLine, string EastLine)
{
    internal string Goal => Question + "\n" + """
        Use only west.txt and east.txt. These are independent lookups. If planning, use one step for each
        file and a final synthesis step. For arithmetic use the calculator. In the final answer give only
        three plain lines: "Result: <answer>", the exact decisive line from west.txt, then the exact decisive
        line from east.txt. Keep each full row label. Omit quotes and markup.
        """;

    internal bool Correct(string answer) => Lines(answer) is [var first, ..]
        && string.Equals(first, $"Result: {Expected}", StringComparison.OrdinalIgnoreCase);

    internal bool Located(string answer, IEnumerable<(string? Origin, string Text)> readings) =>
        Lines(answer) is [_, var west, var east] && west == WestLine && east == EastLine
        && readings.Any(r => r.Origin == "west.txt" && r.Text.Contains(west, StringComparison.Ordinal))
        && readings.Any(r => r.Origin == "east.txt" && r.Text.Contains(east, StringComparison.Ordinal));

    private static string[] Lines(string text) => text.ReplaceLineEndings()
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    internal static readonly Case[] All =
    [
        new("venue", "Which venue is confirmed in both districts? Give its name.",
            "Aspen | proposed | Jetty\nBeech | confirmed | Quarry\nCedar | retired | Grove",
            "Lilac | confirmed | Quarry\nMaple | waitlist | Jetty\nPalm | retired | Grove",
            "Quarry", "Beech | confirmed | Quarry", "Lilac | confirmed | Quarry"),
        new("stock", "How many sealed boxes are available across both sites in total? Give an integer.",
            "Elm | opened | 35\nPine | sealed | 47\nYew | damaged | 12",
            "Birch | damaged | 17\nFir | opened | 31\nOak | sealed | 68",
            "115", "Pine | sealed | 47", "Oak | sealed | 68"),
        new("transfer", "Does the current west departure dock match the current east arrival dock? Give yes or no.",
            "Aster | current departure | North\nRose | former departure | South\nIris | current arrival | West",
            "Dahlia | current departure | North\nPoppy | current arrival | South\nViolet | former arrival | North",
            "no", "Aster | current departure | North", "Poppy | current arrival | South"),
        new("margin", "How many seats remain from the west approved capacity after east confirmed bookings? " +
            "Give an integer.",
            "Slate | proposed capacity | 216\nChalk | old capacity | 185\nLime | approved capacity | 203",
            "Amber | confirmed bookings | 127\nJade | cancelled bookings | 19\nPearl | inquiries | 38",
            "76", "Lime | approved capacity | 203", "Amber | confirmed bookings | 127")
    ];
}
