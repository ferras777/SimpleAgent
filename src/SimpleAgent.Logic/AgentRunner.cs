using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Models.Runs;

namespace SimpleAgent.Logic;

/// <summary>Coordinates model turns and local tools until the task yields a final answer.</summary>
public sealed class AgentRunner : IAgentRunner
{
    /// <summary>Connects the run policy to the session's model, tools and progress observer.</summary>
    /// <param name="client">The model provider.</param>
    /// <param name="tools">The local function dispatcher.</param>
    /// <param name="observer">The session's lifecycle observer.</param>
    /// <param name="options">The validated turn budget.</param>
    /// <param name="logger">The run diagnostics logger.</param>
    public AgentRunner(IModelClient client, ILocalTools tools, IRunObserver observer, IOptions<RunOptions> options,
        ILogger<AgentRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(observer);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.Value.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Invalid model turn budget.");
        }

        _client = client;
        _tools = tools;
        _observer = observer;
        _maxTurns = options.Value.MaxTurns;
        _logger = logger;
    }

    /// <summary>Runs a task and returns the final answer and its observed evidence.</summary>
    /// <param name="task">The user's question and available tools.</param>
    /// <param name="token">Cancels model requests and pending local work.</param>
    public Task<RunResult> RunAsync(AgentTask task, CancellationToken token) => RunAsync(task, token, null);

    /// <summary>Runs a task with its optional external tool session.</summary>
    /// <param name="task">The user's question and available tools.</param>
    /// <param name="token">Cancels model requests and pending tool calls.</param>
    /// <param name="externalTools">The connected session for the task's external tools.</param>
    public Task<RunResult> RunAsync(AgentTask task, CancellationToken token, IExternalTools? externalTools) =>
        RunAsync(task, token, externalTools, null);

    /// <summary>Runs a task with its connected tools and optional user clarification channel.</summary>
    /// <param name="task">The user's question and available tools.</param>
    /// <param name="token">Cancels model, tool and user exchanges.</param>
    /// <param name="externalTools">The connected session for the task's external tools.</param>
    /// <param name="clarification">The channel for a user reply when a question blocks progress.</param>
    public async Task<RunResult> RunAsync(AgentTask task, CancellationToken token, IExternalTools? externalTools,
        IUserClarification? clarification)
    {
        ArgumentNullException.ThrowIfNull(task);
        token.ThrowIfCancellationRequested();
        await using var run = new RunContext(task, _client, _observer, _tools, externalTools, clarification, _maxTurns);
        var chat = new RunChatClient(run);
        using var functions = new FunctionInvokingChatClient(chat)
        {
            AdditionalTools = chat.Functions,
            AllowConcurrentInvocation = false,
            MaximumIterationsPerRequest = _maxTurns,
            MaximumConsecutiveErrorsPerRequest = 0
        };
        var agent = new ChatClientAgent(functions, new ChatClientAgentOptions
        {
            Name = AGENT_NAME,
            UseProvidedChatClientAsIs = true
        });
        using var instrumented = new OpenTelemetryAgent(agent, AGENT_NAME) { EnableSensitiveData = false };
        var response = await instrumented.RunAsync(task.Question, cancellationToken: token);
        var completed = response.Messages.LastOrDefault()?.RawRepresentation as RunResult
            ?? throw new InvalidDataException("Expected a completed run from the agent.");
        _logger.LogDebug("Run completed after {TurnCount} model turns", completed.Turns);
        return completed;
    }

    private const string AGENT_NAME = "SimpleAgent";
    private readonly IModelClient _client;
    private readonly ILocalTools _tools;
    private readonly IRunObserver _observer;
    private readonly int _maxTurns;
    private readonly ILogger<AgentRunner> _logger;
}
