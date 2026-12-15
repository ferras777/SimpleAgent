using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using SimpleAgent.Models.Tools;

namespace SimpleAgent.Hosting;

/// <summary>Compiles a structured planner step to the stable editor and checkpoint format.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record WorkPlanStep
{
    internal static string Compile(JsonElement value, WorkItem item, int number, bool last)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw WorkPlanIssue.Invalid("step_shape", "Expected a typed step.", number);
        }
        WorkPlanStep step;
        try
        {
            step = value.Deserialize<WorkPlanStep>(_options)!;
        }
        catch (JsonException)
        {
            throw WorkPlanIssue.Invalid("step_shape", "Invalid typed step fields.", number);
        }
        int fields = step.Kind switch
        {
            READ or CALCULATE => INPUT_FIELDS, RESEARCH => RESEARCH_FIELDS, _ => ANSWER_FIELDS
        };
        if (value.EnumerateObject().Count() != fields)
        {
            throw WorkPlanIssue.Invalid("step_shape", "Unexpected step fields.", number);
        }
        if (last != (step.Kind == ANSWER))
        {
            throw WorkPlanIssue.Invalid("answer_position", "End the plan with one answer.", number);
        }
        if (step.Kind == CALCULATE)
        {
            if (!item.Validate || step.Operation is null || !_operations.Contains(step.Operation)
                || !ValidReference(step.Left) || !ValidReference(step.Right)
                || step.Instruction is not null || step.File is not null || step.Parallel is not null)
            {
                throw WorkPlanIssue.Invalid("formula_syntax", "Expected an operation and two fact IDs.", number);
            }
            return $"[calc:{step.Operation} {step.Left} {step.Right}]";
        }
        string? text = step.Instruction?.Trim();
        if (step.Kind is not (READ or RESEARCH or ANSWER) || string.IsNullOrEmpty(text)
            || step.Left is not null || step.Right is not null || step.Operation is not null
            || (step.Kind == READ) != (step.File is not null) || last == step.Parallel.HasValue
            || text.StartsWith(WorkGraph.PREFIX, StringComparison.Ordinal)
            || text.StartsWith("[file:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("[calc:", StringComparison.OrdinalIgnoreCase))
        {
            throw WorkPlanIssue.Invalid("step_shape", "Check the step fields and omit editor markers.", number);
        }
        if (step.Parallel == true && (!item.Parallel || number <= item.Results.Length + 1))
        {
            throw WorkPlanIssue.Invalid("parallel_group", "Only group pending independent steps.", number);
        }
        if (step.File is not null)
        {
            if (!WorkDocuments.Names(item).Contains(step.File, StringComparer.OrdinalIgnoreCase))
            {
                throw WorkPlanIssue.Invalid("file_binding", "Use an approved filename.", number);
            }
            text = $"[file:{step.File}] {text}";
        }
        return step.Parallel == true ? WorkGraph.PREFIX + text : text;
    }

    private static bool ValidReference(string? id) =>
        id is not null && System.Text.RegularExpressions.Regex.IsMatch(id, FACT_ID);

    private static object Variant(string kind, object fields)
    {
        var properties = new Dictionary<string, object> { [KIND] = new { type = "string", @enum = new[] { kind } } };
        foreach (var field in JsonSerializer.SerializeToElement(fields).EnumerateObject())
        {
            properties.Add(field.Name, field.Value);
        }
        return new { type = "object", properties, required = properties.Keys.ToArray(), additionalProperties = false };
    }

    private static ChatResponseFormat CreateSchema()
    {
        var text = new { type = "string" };
        var flag = new { type = "boolean" };
        var operation = new { type = "string", @enum = _operations };
        object[] variants =
        [
            Variant(READ, new { file = text, instruction = text, parallel = flag }),
            Variant(RESEARCH, new { instruction = text, parallel = flag }),
            Variant(CALCULATE, new { operation, left = text, right = text }),
            Variant(ANSWER, new { instruction = text })
        ];
        return ChatResponseFormat.ForJsonSchema(JsonSerializer.SerializeToElement(new
        {
            type = "object", additionalProperties = false, required = new[] { "steps" },
            properties = new { steps = new { type = "array", items = new { anyOf = variants } } }
        }), "research_steps");
    }

    public required string Kind { get; init; }
    public string? File { get; init; }
    public string? Instruction { get; init; }
    public bool? Parallel { get; init; }
    public string? Operation { get; init; }
    public string? Left { get; init; }
    public string? Right { get; init; }

    private const int INPUT_FIELDS = 4;
    private const int RESEARCH_FIELDS = 3;
    private const int ANSWER_FIELDS = 2;
    private const string FACT_ID = @"\AF[1-8]\.[1-8]\z";
    private const string KIND = "kind";
    private const string READ = "read";
    private const string RESEARCH = "research";
    private const string CALCULATE = "calculate";
    private const string ANSWER = "answer";
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, AllowDuplicateProperties = false
    };
    private static readonly string[] _operations =
        [.. Enum.GetNames<ArithmeticOperation>().Select(name => name.ToLowerInvariant())];
    internal static readonly ChatResponseFormat Schema = CreateSchema();
}
