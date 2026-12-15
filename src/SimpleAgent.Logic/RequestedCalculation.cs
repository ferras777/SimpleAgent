using System.Globalization;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Logic;

/// <summary>Checks an explicit calculator request against the numeric answer and cited operands.</summary>
internal static class RequestedCalculation
{
    internal static bool Supported(string question, RunResult draft, List<string> records)
    {
        if (CalculationRequest.RequiredValue(question, draft.Answer) is not { } expected)
        {
            return true;
        }
        var attempts = draft.Executions.Where(e => e.Error is null && e.Call.Name == ToolNames.CALCULATOR)
            .Select(e => e.Calculation).OfType<Calculation>();
        return attempts.Any(calculation => calculation.Value == expected && InputsMatch(calculation, records));
    }

    private static bool InputsMatch(Calculation calculation, List<string> records)
    {
        if (records is not [var first, var second] || !Amount(first, out decimal a) || !Amount(second, out decimal b))
        {
            return true;
        }
        return calculation.Left == a && calculation.Right == b || calculation.Left == b && calculation.Right == a;
    }

    private static bool Amount(string row, out decimal amount)
    {
        int position = row.LastIndexOfAny([PIPE, TAB]);
        amount = default;
        return position >= 0 && TryNumber(row[(position + 1)..].Trim(), out amount);
    }

    private static bool TryNumber(string text, out decimal number) =>
        decimal.TryParse(text.Replace(COMMA, DOT).Replace(MINUS, DASH), NUMBER_STYLE,
            CultureInfo.InvariantCulture, out number);

    private const char PIPE = '|';
    private const char TAB = '\t';
    private const char MINUS = '−';
    private const char DASH = '-';
    private const char COMMA = ',';
    private const char DOT = '.';
    private const NumberStyles NUMBER_STYLE = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
}
