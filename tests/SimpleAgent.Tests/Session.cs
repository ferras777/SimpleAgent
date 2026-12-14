using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SimpleAgent.Demo;
using SimpleAgent.Abstractions;
using SimpleAgent.Tools;
using SimpleAgent.Evaluation;
using SimpleAgent.Logic;
using SimpleAgent.Hosting;
using SimpleAgent.OpenAI;
using SimpleAgent.Terminal;
using Spectre.Console;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class Session : IDisposable
{
    public Session(HttpMessageHandler handler, int maxTurns = 6, int timeoutSeconds = 120, bool interactive = false,
        IReportWriter? reports = null, IWebDocumentReader? documents = null, IWebPageReader? pages = null,
        IOcrReader? ocr = null, bool observeEvaluation = false, IEntityReader? entities = null,
        IUserClarification? clarification = null)
    {
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(Output),
            Ansi = interactive ? AnsiSupport.Yes : AnsiSupport.No,
            Interactive = interactive ? InteractionSupport.Yes : InteractionSupport.No
        });
        console.Profile.Width = 180;
        _client = new HttpClient(handler);
        var options = Options.Create(new OpenAiOptions { ApiKey = "fixture", TimeoutSeconds = timeoutSeconds });
        var runOptions = Options.Create(new RunOptions { MaxTurns = maxTurns });
        var trace = new RunTrace(console);
        Observer = new EvaluationObserver(trace);
        Runner = new AgentRunner(new ResponsesClient(_client, options, trace),
            new Toolbox(new TranscriptionClient(_client, options, trace), reports, documents, pages, ocr,
                new ArchiveReader(), new SqliteWorksheetReader(), entities),
            observeEvaluation ? Observer : trace, runOptions, Logger);
        ConsoleSession = new ConsoleSession(Runner, trace, options, clarification);
    }

    public void Dispose()
    {
        _client.Dispose();
        Output.Dispose();
    }

    public StringWriter Output { get; } = new();
    public ConsoleSession ConsoleSession { get; }
    public AgentRunner Runner { get; }
    public EvaluationObserver Observer { get; }
    public RecordingLogger<AgentRunner> Logger { get; } = new();
    private readonly HttpClient _client;
}
