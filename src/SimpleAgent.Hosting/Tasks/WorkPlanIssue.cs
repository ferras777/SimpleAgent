namespace SimpleAgent.Hosting;

/// <summary>Identifies a failed planning rule without recording the model response.</summary>
/// <param name="Code">Stable rule identifier.</param>
/// <param name="Step">One-based step in the complete plan when known.</param>
public sealed record WorkPlanIssue(string Code, int? Step)
{
    internal static InvalidDataException Invalid(string code, string message, int? step = null)
    {
        var error = new InvalidDataException(message);
        error.Data[typeof(WorkPlanIssue)] = new WorkPlanIssue(code, step);
        return error;
    }

    internal static WorkPlanIssue From(Exception error) =>
        error.Data[typeof(WorkPlanIssue)] as WorkPlanIssue ?? new(error switch
        {
            System.Text.Json.JsonException => "plan_json",
            ArgumentException => "plan_steps",
            _ => "invalid_plan"
        }, null);
}
