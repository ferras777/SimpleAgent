namespace SimpleAgent.Models.Runs;

/// <summary>Describes a rejected final answer without retaining the answer or source text.</summary>
/// <param name="Code">The evidence check that rejected the last draft.</param>
/// <param name="Turns">Number of completed model turns, including any repair.</param>
/// <param name="Tokens">Total reported tokens when every turn supplied usage.</param>
public sealed record EvidenceRejection(string Code, int Turns, long? Tokens)
{
    /// <summary>Reads the final evidence check from a run failure, if present.</summary>
    /// <param name="error">Exception caught at the run boundary.</param>
    public static EvidenceRejection? From(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error.Data[typeof(EvidenceRejection)] as EvidenceRejection;
    }

    /// <summary>Identifies a missing or misordered verbatim record.</summary>
    public const string SOURCE_LINES = "source_lines";
    /// <summary>Identifies a malformed or unsupported result field.</summary>
    public const string RESULT_FIELD = "result_field";
    /// <summary>Identifies an unverified calculation.</summary>
    public const string CALCULATION = "calculation";
}
