using System.Text.Json;

namespace SimpleAgent.OpenAI;

/// <summary>Constrains the reserved evaluation turn to a single answer with its exact formatting.</summary>
internal static class EvaluationAnswerFormat
{
    internal static string Decode(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.EnumerateObject().Count() == 1 &&
                root.TryGetProperty(ANSWER, out var answer) && answer.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(answer.GetString()))
            {
                return answer.GetString()!;
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(INVALID_ANSWER, ex);
        }

        throw new InvalidDataException(INVALID_ANSWER);
    }

    internal const string NAME = "evaluation_answer";
    private const string ANSWER = "answer";
    private const string INVALID_ANSWER = "Expected one nonempty answer string in the evaluation response.";
    internal static readonly object Text = new
    {
        format = new
        {
            type = "json_schema",
            name = NAME,
            strict = true,
            schema = new
            {
                type = "object",
                properties = new
                {
                    answer = new
                    {
                        type = "string",
                        description = "Only the final answer in the requested format. Omit tool calls and work."
                    }
                },
                required = new[] { ANSWER },
                additionalProperties = false
            }
        }
    };
}
