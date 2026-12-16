using System.Globalization;

namespace SimpleAgent.Models.Tools;

/// <summary>A decimal result and its equation, produced by the same arithmetic operation.</summary>
public sealed class Calculation
{
    private Calculation(ArithmeticOperation operation, decimal value, string equation, decimal left, decimal right)
    {
        Operation = operation;
        Value = value;
        Equation = equation;
        Left = left;
        Right = right;
    }

    /// <summary>Evaluates an operation on two decimal operands using invariant notation.</summary>
    /// <param name="operation">The requested arithmetic operation.</param>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    public static Calculation Evaluate(ArithmeticOperation operation, decimal left, decimal right)
    {
        (decimal result, string symbol) = operation switch
        {
            ArithmeticOperation.Add => (left + right, "+"),
            ArithmeticOperation.Subtract => (left - right, "−"),
            ArithmeticOperation.Multiply => (left * right, "×"),
            ArithmeticOperation.Divide when right == 0 => throw new ArithmeticException("Division by zero."),
            ArithmeticOperation.Divide => (left / right, "÷"),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        string equation = string.Create(CultureInfo.InvariantCulture, $"{left} {symbol} {right} = {result}");
        return new Calculation(operation, result, equation, left, right);
    }

    /// <summary>Gets the operation performed by the calculator.</summary>
    public ArithmeticOperation Operation { get; }
    /// <summary>Gets the first operand used by the calculator.</summary>
    public decimal Left { get; }
    /// <summary>Gets the second operand used by the calculator.</summary>
    public decimal Right { get; }
    /// <summary>Gets the decimal value.</summary>
    public decimal Value { get; }
    /// <summary>Gets the invariant trace equation.</summary>
    public string Equation { get; }
}
