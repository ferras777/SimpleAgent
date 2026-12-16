using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SimpleAgent.Evaluation;
using SimpleAgent.Hosting;

namespace AutonomousPilot;

/// <summary>Isolates each attempt from chat settings, saved tasks, web access and external tools.</summary>
internal static class Composition
{
    internal static IHost Build(string root, Meter meter, bool live) => Create(root, meter, live);

    internal static IHost RestartHost(string root, RestartTransport transport) => Create(root, transport, false);

    private static IHost Create(string root, HttpMessageHandler transport, bool live)
    {
        var settings = new MemoryConfigurationSource
        {
            InitialData = new Dictionary<string, string?>
            {
                [KEY] = live ? Environment.GetEnvironmentVariable(KEY) : "offline",
                ["SimpleAgent:Model"] = MODEL,
                ["SimpleAgent:MaxTurns"] = LIMIT.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["SimpleAgent:AgentPolicies:WebSearch"] = "Deny",
                ["SimpleAgent:AgentPolicies:WebRead"] = "Deny",
                ["SimpleAgent:AgentPolicies:FileWrite"] = "Deny",
                ["SimpleAgent:AgentPolicies:ExternalMcp"] = "Deny"
            }
        };
        return SimpleAgent.Hosting.Composition.Build(Command.Parse(["ask", "Pilot", "--no-web", "--plain"]),
            settings, services =>
            {
                services.AddSingleton<IModelConnection>(_ =>
                {
                    var budget = new EvaluationBudget(LIMIT, transport);
                    return new ModelConnection(live || transport is Meter { Trace.RetryEnabled: true }
                        ? new OverloadRetry(budget, playback: !live) : budget);
                });
                services.AddSingleton<IOptions<WorkOptions>>(Options.Create(new WorkOptions
                {
                    Root = root, MaxRequests = LIMIT
                }));
            });
    }

    private const string KEY = "OPENAI_API_KEY";
    internal const int LIMIT = 10;
    internal const string MODEL = "gpt-5.4-mini";
}
