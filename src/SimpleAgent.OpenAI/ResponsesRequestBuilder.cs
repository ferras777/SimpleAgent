using System.Text.Json;
using System.Text.RegularExpressions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using Microsoft.Extensions.AI;

namespace SimpleAgent.OpenAI;

/// <summary>Maps task permissions, conversation state and results to a Responses payload.</summary>
internal static class ResponsesRequestBuilder
{
    internal static async Task<(Dictionary<string, object> Payload, bool StructuredAnswer)> BuildAsync(
        AgentTask task, ToolContinuation? continuation, OpenAiOptions options, IResponseProgress trace,
        TimeProvider timeProvider, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(task);
        bool directDocument = continuation is null && task.OffersBuiltInTool(ToolNames.OPEN_DOCUMENT)
            && _documentLink.IsMatch(task.Question);
        bool linkedPage = continuation is null && task.OffersBuiltInTool(ToolNames.READ_WEB_PAGE)
            && MentionsWebPage(task.Question);
        bool readingDocument = continuation?.Outputs.Any(result => result.DocumentSource is not null) == true;
        bool canSearchWeb = task.OffersBuiltInTool(ToolNames.WEB)
            && !(directDocument || linkedPage || readingDocument);
        var advertised = task.Tools.Where(name =>
            name != ToolNames.WEB || canSearchWeb || task.ExternalTools.ContainsKey(name));
        var provider = new ResearchContextProvider(task, continuation, canSearchWeb, timeProvider);
        var prompt = await provider.ResolveAsync(token);
        var payload = new Dictionary<string, object>
        {
            ["model"] = options.Model,
            ["instructions"] = prompt.Instructions ?? throw new InvalidDataException("Missing task instructions."),
            ["input"] = TurnInput(prompt.Messages ?? [], continuation),
            ["tools"] = ToolSchemaMapper.Definitions(task, advertised),
            ["max_output_tokens"] = MAX_OUTPUT_TOKENS,
            ["stream"] = true,
            ["store"] = true
        };
        if (options.Model == OpenAiOptions.DEFAULT_MODEL &&
            (task.CompletedTurns >= REASONING_THRESHOLD || task.PendingChecks > 0))
        {
            payload["reasoning"] = new { effort = task.CanQueryAcrossFiles ? "medium" : "low" };
        }

        if (task.PreferSequentialOpens)
        {
            payload["parallel_tool_calls"] = false;
        }

        bool structuredAnswer = task.IsFinalTurn && task.AnswerOnly && options.Model == OpenAiOptions.DEFAULT_MODEL;
        if (structuredAnswer)
        {
            payload["text"] = EvaluationAnswerFormat.Text;
        }

        if (task.IsFinalTurn)
        {
            payload["tool_choice"] = "none";
        }
        else if (directDocument)
        {
            payload["tool_choice"] = new { type = "function", name = ToolNames.OPEN_DOCUMENT };
        }
        else if (canSearchWeb)
        {
            payload["max_tool_calls"] = MAX_HOSTED_CALLS_PER_TURN;
        }

        if (continuation is not null)
        {
            payload["previous_response_id"] = continuation.Origin.Id.Value;
            if (continuation.IsSearchRetry)
            {
                trace.Detail("Web search", "Retrying after a provider failure");
            }
            else if (continuation.IsCheckpointRetry)
            {
                trace.Detail("Checkpoint", "Retrying after an unverified answer");
            }
        }

        if (continuation is null && task.PreviousResponse is { } previous)
        {
            payload["previous_response_id"] = previous.Value;
        }

        if (trace is IResponseDiagnostics diagnostics)
        {
            var choice = JsonSerializer.Serialize(payload.GetValueOrDefault("tool_choice", "auto"));
            int outputs = continuation?.Outputs.Length ?? 0;
            diagnostics.Trace("HTTP request", $"POST {ResponsesClient.Endpoint}\nModel: {options.Model} · " +
                $"timeout: {options.TimeoutSeconds}s · output limit: {MAX_OUTPUT_TOKENS} tokens\n" +
                $"Previous response: {payload.GetValueOrDefault("previous_response_id", "none")} · " +
                $"tool results submitted: {outputs}\nTool choice: {choice}\nTools: {string.Join(", ", advertised)}");
        }

        return (payload, structuredAnswer);
    }

    private static object TurnInput(IEnumerable<ChatMessage> messages, ToolContinuation? continuation)
    {
        if (continuation is null || continuation.Outputs.IsEmpty)
        {
            var input = messages.ToArray();
            return input is [var first] && first.Role == ChatRole.User ? first.Text
                : input.Select(message => new { role = message.Role.Value, content = message.Text });
        }

        return continuation.Outputs.Select(result =>
            new { type = "function_call_output", call_id = result.Call.Id.Value, output = ToolOutput(result) });
    }

    private static object ToolOutput(ToolExecution result)
    {
        if (result.Checkpoint is { Verified: true } check)
        {
            return JsonSerializer.Serialize(new { result = result.Output, checkpoint = new
            {
                requirement = check.Requirement, source = check.Source, evidence = check.Evidence
            } });
        }

        if (result.Image is not { } image)
        {
            return result.Output;
        }

        string url = "data:image/jpeg;base64," + Convert.ToBase64String(image.Jpeg.AsSpan());
        return new[] { new { type = "input_image", image_url = url, detail = "low" } };
    }

    private static bool MentionsWebPage(string question) => _webLink.Matches(question).Any(match =>
        Uri.TryCreate(match.Value.TrimEnd(_sentencePunctuation), UriKind.Absolute, out var link) &&
        Path.GetExtension(link.AbsolutePath).ToLowerInvariant() is "" or ".html" or ".htm"
            or ".php" or ".asp" or ".aspx");

    private static readonly char[] _sentencePunctuation = ['.', ',', ';', '!', ')', ']'];
    private static readonly Regex _webLink = new("""https://[^\s<>"']+""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex _documentLink = new(
        """https://[^/\s<>"']+/[^\s<>"'?#]*\.(?:pdf|csv|xlsx)(?=[?#\s)\]>"',;!]|\.(?:\s|$)|$)""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private const int MAX_OUTPUT_TOKENS = 1024;
    private const int REASONING_THRESHOLD = 2;
    private const int MAX_HOSTED_CALLS_PER_TURN = 3;
}
