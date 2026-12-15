using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SimpleAgent.Logic;

/// <summary>Measures agent work without recording prompts, identifiers, arguments or exception text.</summary>
internal static class AgentTelemetry
{
    internal static async Task<T> MeasureAsync<T>(string operation, Func<Task<T>> work,
        int? turn = null, string? tool = null)
    {
        using var span = _source.StartActivity(operation);
        span?.SetTag("agent.turn", turn);
        span?.SetTag("agent.tool", tool);
        long start = Stopwatch.GetTimestamp();
        string outcome = "error";
        try
        {
            var result = await work();
            outcome = "completed";
            return result;
        }
        catch (OperationCanceledException)
        {
            outcome = "cancelled";
            throw;
        }
        catch
        {
            span?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
        finally
        {
            span?.SetTag("agent.outcome", outcome);
            _duration.Record(Stopwatch.GetElapsedTime(start).TotalSeconds,
                new KeyValuePair<string, object?>("operation", operation),
                new KeyValuePair<string, object?>("outcome", outcome));
        }
    }

    internal static void RecordUsage(long? tokens)
    {
        if (tokens.HasValue)
        {
            _tokens.Add(tokens.Value);
        }
    }

    internal static void RecordTool(bool failed) =>
        _tools.Add(1, new KeyValuePair<string, object?>("outcome", failed ? "failed" : "completed"));

    internal static void RecordRecovery() => _recoveries.Add(1);

    internal const string MODEL = "model.request";
    internal const string TOOL = "tool.invoke";
    internal const string RESEARCH = "research.run";
    internal const string PLAN = "plan.run";
    private const string SOURCE = "SimpleAgent.Operations";
    private static readonly ActivitySource _source = new(SOURCE);
    private static readonly Meter _meter = new(SOURCE);
    private static readonly Histogram<double> _duration = _meter.CreateHistogram<double>("agent.duration", "s");
    private static readonly Counter<long> _tokens = _meter.CreateCounter<long>("agent.tokens");
    private static readonly Counter<long> _tools = _meter.CreateCounter<long>("agent.tools");
    private static readonly Counter<long> _recoveries = _meter.CreateCounter<long>("agent.recoveries");
}
