using System.Diagnostics;
using System.Globalization;
using SimpleAgent.Abstractions;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using SimpleAgent.OpenAI;
using Spectre.Console;

namespace SimpleAgent.Terminal;

/// <summary>Presents the beginning, progress and end of a command in the terminal.</summary>
internal interface IRunTrace : IRunObserver, IResponseProgress
{
    /// <summary>Opens the task timeline.</summary>
    /// <param name="command">The command being displayed.</param>
    /// <param name="task">The input task.</param>
    /// <param name="model">The model identifier.</param>
    void Begin(Command command, AgentTask task, string model);
    /// <summary>Displays activity while waiting for the supplied work.</summary>
    /// <param name="work">The operation to await.</param>
    Task<T> WaitAsync<T>(Func<Task<T>> work);
    /// <summary>Closes the timeline with the final answer.</summary>
    /// <param name="result">The completed run.</param>
    void Finish(RunResult result);
}
