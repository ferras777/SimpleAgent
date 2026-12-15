using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.ML.Tokenizers;

namespace SimpleAgent.OpenAI;

/// <summary>Budgets request text and evicts complete exchanges from local history.</summary>
internal static class ResearchWindow
{
    internal static void Fit(IList<ChatMessage> messages, ChatOptions options, int window, IResponseProgress trace)
    {
        long required = Count(options.Instructions) + (options.MaxOutputTokens ?? 0);
        foreach (var tool in options.Tools ?? [])
        {
            required += FRAME + Count(tool.Name) + Count(tool.Description);
            if (tool is AIFunctionDeclaration function)
            {
                required += Count(function.JsonSchema.GetRawText());
            }
        }

        var costs = messages.Select(Cost).ToArray();
        required += costs.Sum();
        int removed = 0;
        if (required > window && messages is List<ChatMessage> history)
        {
            // A user image accompanying a tool result belongs to that exchange, not a new task.
            int goal = history.FindLastIndex(IsGoal);
            if (goal >= 0)
            {
                int oldest = 0;
                while (required > window && oldest < goal)
                {
                    int next = history.FindIndex(oldest + 1, IsGoal);
                    required -= costs[oldest..next].Sum();
                    oldest = next;
                }

                // Preserve the goal, its guidance and the most recent assistant call with all its results.
                int first = history.FindIndex(goal, IsAssistant);
                int end = first;
                while (required > window && end >= 0 && history.FindIndex(end + 1, IsAssistant) is >= 0 and var next)
                {
                    required -= costs[end..next].Sum();
                    end = next;
                }
                if (end > first)
                {
                    history.RemoveRange(first, end - first);
                    removed += end - first;
                }
                history.RemoveRange(0, oldest);
                removed += oldest;
            }
        }
        if (required > window)
        {
            throw new InvalidOperationException($"Research context needs approximately {required} tokens. " +
                "Increase SimpleAgent__ResearchContextTokens or reduce the question, tool results or tool catalog.");
        }
        trace.Detail("Context", $"Estimated text and output reserve: {required}/{window}. Removed {removed} messages.");
    }

    internal static string Excerpt(string text, string question, int limit)
    {
        if (Count(text) <= limit)
        {
            return text;
        }

        // Retain a heading, the best matching evidence line and a tail for totals and pagination hints.
        var query = _terms.Matches(question).Select(match => match.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int part = (limit - Count(OMISSION) * SEPARATORS) / PARTS;
        int start = _tokenizer.Value.GetIndexByTokenCount(text, part, out _, out _);
        int end = _tokenizer.Value.GetIndexByTokenCountFromEnd(text, part, out _, out _);
        string evidence = text[start..end].Split(NEWLINE, StringSplitOptions.RemoveEmptyEntries)
            .MaxBy(line => _terms.Matches(line).Select(match => match.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count(query.Contains)) ?? string.Empty;
        int length = _tokenizer.Value.GetIndexByTokenCount(evidence, part, out _, out _);
        string excerpt = text[..start] + OMISSION + evidence[..length] + OMISSION + text[end..];
        int boundary = _tokenizer.Value.GetIndexByTokenCount(excerpt, limit, out _, out _);
        return excerpt[..boundary];
    }

    private static bool IsGoal(ChatMessage message) =>
        message.Role == ChatRole.User && !message.Contents.OfType<DataContent>().Any();

    private static bool IsAssistant(ChatMessage message) => message.Role == ChatRole.Assistant;

    private static long Cost(ChatMessage message)
    {
        long cost = FRAME;
        foreach (var content in message.Contents)
        {
            cost += content switch
            {
                TextContent text => Count(text.Text),
                FunctionCallContent call => Count(call.Name) + Count(call.CallId)
                    + Count(JsonSerializer.Serialize(call.Arguments)),
                FunctionResultContent result => Count(result.CallId) + Count(result.Result as string),
                _ => 0
            };
        }
        return cost;
    }

    private static int Count(string? text) => string.IsNullOrEmpty(text) ? 0 : _tokenizer.Value.CountTokens(text);

    private const int FRAME = 8;
    private const int PARTS = 3;
    private const int SEPARATORS = PARTS - 1;
    private const char NEWLINE = '\n';
    private const string OMISSION = "\n[... excerpt ...]\n";
    private const string ENCODING = "o200k_base";
    private static readonly Lazy<Tokenizer> _tokenizer = new(() => TiktokenTokenizer.CreateForEncoding(ENCODING));
    private static readonly Regex _terms = new(@"[\p{L}\p{N}]+", RegexOptions.NonBacktracking);
}
