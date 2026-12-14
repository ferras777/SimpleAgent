using System.Text.Json;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Measurements;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.Tools;

/// <summary>Describes one validated arithmetic operation.</summary>
/// <param name="Operation">The selected operation.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
internal sealed record CalculatorRequest(ArithmeticOperation Operation, decimal Left, decimal Right)
{
    internal Calculation Evaluate() => Calculation.Evaluate(Operation, Left, Right);

    internal static CalculatorRequest Parse(JsonElement args)
    {
        decimal left = args.GetProperty("left").GetDecimal();
        decimal right = args.GetProperty("right").GetDecimal();
        string? operation = args.GetProperty("operation").GetString();
        if (operation is null || !_operations.TryGetValue(operation, out var value))
        {
            throw new FormatException("Use add, subtract, multiply or divide.");
        }

        return new CalculatorRequest(value, left, right);
    }

    private static readonly Dictionary<string, ArithmeticOperation> _operations =
        Enum.GetValues<ArithmeticOperation>().ToDictionary(operation => operation.ToString().ToLowerInvariant());
}
