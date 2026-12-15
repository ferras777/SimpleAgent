using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SimpleAgent.Abstractions;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;

namespace AutonomousPilot;

/// <summary>Compares the ordinary runner and both checked task modes in a single bounded round.</summary>
internal static class Program
{
    private static async Task Main(string[] args)
    {
        if (args is [RestartCheck.RECOVER])
        {
            await RestartCheck.RecoverGuestAsync();
            return;
        }
        if (args is [RestartCheck.CHECK or RestartCheck.CHILD, var directory])
        {
            await RestartCheck.RunAsync(directory, args[0] == RestartCheck.CHILD);
            return;
        }
        var cases = args switch
        {
            [CHECK or LIVE, _] => Case.All,
            [CHECK or LIVE, _, FRESH] => Case.Fresh,
            [CHECK or LIVE, _, HOLDOUT] => Case.Holdout,
            [CHECK or LIVE, _, STRUCTURED] => Case.Structured,
            _ => throw new ArgumentException("Use --check or --live, a new directory and optional suite flag.")
        };
        if (Directory.Exists(args[1])
            || cases.Length * _modes.Length * Composition.LIMIT > Meter.CEILING)
        {
            throw new ArgumentException("Check the request ceiling and choose a new output directory.");
        }
        bool live = args[0] == LIVE;
        string root = Directory.CreateDirectory(args[1]).FullName;
        using var report = new StreamWriter(File.Open(Path.Combine(root, "results.jsonl"), FileMode.CreateNew))
        {
            AutoFlush = true
        };
        int total = 0;
        foreach (var (index, sample) in cases.Index())
        {
            string source = Directory.CreateDirectory(Path.Combine(root, sample.Id)).FullName;
            string[] paths = [Path.Combine(source, "west.txt"), Path.Combine(source, "east.txt")];
            File.WriteAllText(paths[0], sample.West);
            File.WriteAllText(paths[1], sample.East);
            CheckKey(sample);
            foreach (int offset in Enumerable.Range(0, _modes.Length))
            {
                string mode = _modes[(index + offset) % _modes.Length];
                string name = $"{sample.Id}-{mode}";
                string store = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
                using var meter = new Meter(live);
                using var host = Composition.Build(store, meter, live);
                await host.StartAsync();
                var services = host.Services;
                var files = await Task.WhenAll(paths.Select(path => AgentHost.LoadAttachmentAsync(path, default)));
                if (!live)
                {
                    await CheckLimitAsync(services.GetRequiredService<IModelConnection>().Http, meter);
                }
                else
                {
                    await RunAsync(sample, mode, name, services, files, paths, meter, report);
                }
                total += meter.Calls;
                await host.StopAsync();
            }
        }
        if (!live)
        {
            await CheckCeilingAsync(total);
        }
        Console.Error.WriteLine($"Total requests: {total}. Live: {live}.");
    }

    private static async Task RunAsync(Case sample, string mode, string name, IServiceProvider services,
        Attachment[] files, string[] paths, Meter meter, StreamWriter report)
    {
        var runner = services.GetRequiredService<IAgentRunner>();
        var engine = services.GetRequiredService<IWorkEngine>();
        var task = AgentTask.ForChat(sample.Goal, files, null);
        var setup = new WorkSetup { Files = paths, Validate = true, Parallel = mode == PARALLEL };
        var timer = Stopwatch.StartNew();
        RunResult? run = null;
        WorkItem? job = null;
        string? failure = null;
        try
        {
            if (mode == SINGLE)
            {
                run = await runner.RunAsync(task, default);
            }
            else
            {
                job = await engine.CreateAsync(name, sample.Goal, setup, null, default);
            }
        }
        catch (Exception ex)
        {
            failure = ex.GetType().Name;
            job = services.GetRequiredService<IWorkStore>().List().SingleOrDefault();
        }
        timer.Stop();
        var row = Score(sample, mode, run, job, meter, timer.ElapsedMilliseconds, failure);
        report.WriteLine(row);
        Console.Error.WriteLine(row);
        if (failure != null && (meter.TransportError || meter.Calls == 0))
        {
            throw new InvalidOperationException("Run interrupted. Inspect the partial report.");
        }
    }

    private static string Score(Case sample, string mode, RunResult? run, WorkItem? job, Meter meter,
        long elapsed, string? failure)
    {
        bool completed = failure is null && (run is not null || job?.State == WorkState.Completed);
        string answer = completed ? run?.Answer ?? job!.Results[^1] : string.Empty;
        var readings = run?.Executions.Where(e => e.Error is null).Select(e => (e.Origin, e.Output))
            ?? job?.Evidence.SelectMany(step => step.Sources).Where(s => s.Document)
                .Select(s => ((string?)s.Origin, s.Excerpt)) ?? [];
        bool missing = (run?.Turns ?? job?.Requests) != meter.Calls
            || (job is null ? run?.Tokens is null : job.MissingUsage || job.Timeline.Any(r => r.Total is null));
        return JsonSerializer.Serialize(new
        {
            sample.Id, Mode = mode, Composition.MODEL, Composition.LIMIT, meter.Calls, meter.Overlap,
            Milliseconds = elapsed, Tokens = run?.Tokens ?? job?.Tokens, MissingUsage = missing,
            Status = failure ?? job?.State.ToString() ?? "Completed", Answer = answer,
            Correct = completed && sample.Correct(answer), Located = completed && sample.Located(answer, readings),
            RecoveredRows = job?.Evidence.Any(step => step.RecoveredRows) ?? false,
            CalculatorVerified = sample.CalculatorVerified(run, job),
            Rejected = job?.Rejections ?? 0, Repairs = job?.Repairs ?? 0, Graph = job?.Graph,
            PlanIssues = job?.Timeline.Where(r => r.PlanIssue != null).Select(r => new { r.Number, r.PlanIssue }),
            Reason = job?.Error, Failure = job?.Failure
        });
    }

    private static void CheckKey(Case sample)
    {
        (string?, string)[] readings = [("west.txt", sample.West), ("east.txt", sample.East)];
        string key = $"Result: {sample.Expected}\n{sample.WestLine}\n{sample.EastLine}";
        if (!sample.Correct(key) || !sample.Located(key, readings)
            || sample.Correct(key.Replace(sample.Expected, "wrong", StringComparison.Ordinal))
            || sample.Located(key, [("west.txt", sample.East), ("east.txt", sample.West)])
            || sample.Located(key, []) || sample.Located(key.Replace(sample.EastLine, "wrong"), readings))
        {
            throw new InvalidDataException(sample.Id);
        }
    }

    private static async Task CheckLimitAsync(HttpClient client, Meter meter)
    {
        for (int attempt = 0; attempt <= Composition.LIMIT; attempt++)
        {
            try
            {
                using var response = await client.PostAsync(Meter.Endpoint, null);
            }
            catch (InvalidOperationException) when (attempt == Composition.LIMIT && meter.Calls == Composition.LIMIT)
            {
                return;
            }
        }
        throw new InvalidOperationException("Failed to enforce the per-attempt limit.");
    }

    private static async Task CheckCeilingAsync(int total)
    {
        using var meter = new Meter(false);
        using var client = new HttpClient(meter, disposeHandler: false);
        try
        {
            using var response = await client.PostAsync(Meter.Endpoint, null);
        }
        catch (InvalidOperationException) when (total == Meter.CEILING && meter.Calls == 0)
        {
            return;
        }
        throw new InvalidOperationException("The offline run must exercise the entire shared allowance.");
    }

    private const string SINGLE = "single";
    private const string PARALLEL = "parallel";
    private const string CHECK = "--check";
    private const string STRUCTURED = "--structured";
    private const string HOLDOUT = "--holdout";
    private const string FRESH = "--fresh";
    private const string LIVE = "--live";
    private static readonly string[] _modes = [SINGLE, "sequential", PARALLEL];
}
