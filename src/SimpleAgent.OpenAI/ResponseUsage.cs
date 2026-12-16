using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

/// <summary>Reads and formats the optional usage fields in completed or partial responses.</summary>
internal static class ResponseUsage
{
    internal static void Attach(Exception error, JsonElement response)
    {
        JsonElement usage = default;
        if (response.ValueKind == JsonValueKind.Object)
        {
            response.TryGetProperty("usage", out usage);
        }
        long? Count(string key) => usage.ValueKind == JsonValueKind.Object && usage.TryGetProperty(key, out var value)
            && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long count) ? count : null;

        FailedUsage.Attach(error, Count("total_tokens"), Count("input_tokens"), Count("output_tokens"));
    }

    internal static string DescribeUsage(JsonElement response)
    {
        if (response.ValueKind != JsonValueKind.Object || !response.TryGetProperty("usage", out var usage) ||
            usage.ValueKind != JsonValueKind.Object)
        {
            return "Usage unreported by provider.";
        }

        static string Count(JsonElement source, string field) =>
            source.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt64(out long count) ? count.ToString("N0") : "unreported";

        string text = $"Input: {Count(usage, "input_tokens")} · Output: {Count(usage, "output_tokens")} · " +
            $"Total: {Count(usage, "total_tokens")}";
        if (usage.TryGetProperty("input_tokens_details", out var input) && input.ValueKind == JsonValueKind.Object)
        {
            text += $"\nCached input: {Count(input, "cached_tokens")}";
        }
        if (usage.TryGetProperty("output_tokens_details", out var output) && output.ValueKind == JsonValueKind.Object)
        {
            text += $"\nReasoning tokens in output: {Count(output, "reasoning_tokens")}";
        }
        return text;
    }
}
