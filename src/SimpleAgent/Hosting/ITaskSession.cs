using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Logic;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.OpenAI;
using SimpleAgent.Terminal;
using SimpleAgent.Tools;

namespace SimpleAgent.Hosting;

/// <summary>Runs a command for a single question or one row of a batch.</summary>
internal interface ITaskSession
{
    /// <summary>Runs one question and reports its result.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="token">Cancels execution.</param>
    /// <param name="externalTools">Optional live external tools.</param>
    Task<RunResult> RunAsync(Command command, CancellationToken token, IExternalTools? externalTools = null);
}
