using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SimpleAgent.Hosting;

/// <summary>Publishes task phase spans and aggregate usage without names, paths, prompts or answers.</summary>
internal static class WorkTelemetry
{
    internal static async Task<T> MeasureAsync<T>(string phase, Func<Task<T>> action)
    {
        using var span = _source.StartActivity("task.phase");
        span?.SetTag(PHASE, phase);
        string outcome = "error";
        long start = Stopwatch.GetTimestamp();
        try
        {
            var result = await action();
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
            span?.SetTag(OUTCOME, outcome);
            _seconds.Record(Stopwatch.GetElapsedTime(start).TotalSeconds,
                new KeyValuePair<string, object?>(PHASE, phase), new KeyValuePair<string, object?>(OUTCOME, outcome));
        }
    }

    internal static void Started() => _requests.Add(1);

    internal static void Record(WorkRequest request)
    {
        if (request.Total is { } count)
        {
            _tokens.Add(count);
        }
        if (request.EstimatedUsd is { } usd)
        {
            _cost.Add((double)usd);
        }
        if (request.ToolErrors > 0)
        {
            _errors.Add(request.ToolErrors);
        }
    }

    internal static void ToolError() => _errors.Add(1);

    private const string PHASE = "task.phase";
    private const string OUTCOME = "task.outcome";
    private static readonly ActivitySource _source = new(AgentHost.OPERATIONS);
    private static readonly Meter _meter = new(AgentHost.OPERATIONS);
    private static readonly Histogram<double> _seconds = _meter.CreateHistogram<double>("task.duration", "s");
    private static readonly Counter<long> _requests = _meter.CreateCounter<long>("task.requests");
    private static readonly Counter<long> _tokens = _meter.CreateCounter<long>("task.tokens");
    private static readonly Counter<long> _errors = _meter.CreateCounter<long>("task.tool.errors");
    private static readonly Counter<double> _cost = _meter.CreateCounter<double>("task.estimated.usd", "USD");
}
