using System.Text.Json;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

/// <summary>Maps completed Responses API messages into validated model turns.</summary>
internal sealed class ResponseParser : IResponseDeserializer
{
    internal ResponseParser(bool structuredAnswer) => _structuredAnswer = structuredAnswer;

    /// <inheritdoc/>
    public ModelTurn Parse(JsonElement response)
    {
        try
        {
            return ReadTurn(response);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException(ex.Message, ex);
        }
    }

    private ModelTurn ReadTurn(JsonElement response)
    {
        List<FunctionCall> calls = [];
        List<string> parts = [];
        List<string> searches = [];
        List<SourceCitation> sources = [];
        foreach (JsonElement item in response.GetProperty("output").EnumerateArray())
        {
            switch (item.GetProperty("type").GetString())
            {
                case "function_call":
                    calls.Add(new(new ToolCallId(item.Required("call_id")), item.Required("name"),
                        item.Required("arguments")));
                    break;
                case "web_search_call":
                    bool reported = item.TryGetProperty("status", out var status)
                        && status.ValueKind == JsonValueKind.String;
                    searches.Add(reported ? status.GetString()! : "unreported");
                    break;
                case "message":
                    ReadMessage(item, parts, sources);
                    break;
            }
        }

        if (_structuredAnswer && parts.Count > 1)
        {
            throw new InvalidDataException("Expected a single evaluation answer.");
        }

        int? tokens = response.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object &&
            usage.TryGetProperty("total_tokens", out var total) && total.ValueKind == JsonValueKind.Number &&
            total.TryGetInt32(out int count) ? count : null;
        static long? Count(JsonElement details, string field) =>
            details.ValueKind == JsonValueKind.Object && details.TryGetProperty(field, out var value)
            && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long amount) && amount >= 0
                ? amount : null;
        return new(new ResponseId(response.Required("id")), calls, string.Join("\n", parts), sources, tokens, searches)
        {
            InputTokens = Count(usage, "input_tokens"),
            OutputTokens = Count(usage, "output_tokens")
        };
    }

    private void ReadMessage(JsonElement item, List<string> parts, List<SourceCitation> sources)
    {
        foreach (JsonElement part in item.GetProperty("content").EnumerateArray())
        {
            switch (part.Required("type"))
            {
                case "output_text":
                    string text = part.Required("text");
                    parts.Add(_structuredAnswer ? EvaluationAnswerFormat.Decode(text) : text);
                    if (part.TryGetProperty("annotations", out var annotations))
                    {
                        foreach (JsonElement citation in annotations.EnumerateArray())
                        {
                            if (citation.Required("type") == "url_citation")
                            {
                                sources.Add(new SourceCitation(citation.Required("title"), citation.Required("url")));
                            }
                        }
                    }

                    break;
                case "refusal":
                    parts.Add(part.Required("refusal"));
                    break;
            }
        }
    }

    private readonly bool _structuredAnswer;
}
