# Running the agent from two applications

The [CLI](../src/SimpleAgent/Program.cs) owns the terminal and command syntax. [SealBot](../src/SealBot/Conversations/ChatSession.cs) owns a conversation. Both use [AgentHost](../src/SimpleAgent.Hosting/Hosting/Composition.cs) to bind settings, register the shared model connection and select adapters. The desktop executable has no reference to the CLI.

```mermaid
flowchart TD
    CLI[CLI or GAIA] --> Host[Shared host]
    WPF[SealBot] --> Host
    Host --> Runner[Agent runner]
    Runner --> Model[IModelClient]
    Model --> Provider[OpenAI transport and SSE]
    Provider --> Prompts[Versioned instructions]
    Runner --> Local[ILocalTools]
    Local --> Documents[Document formats and OCR]
    Local --> Web[Pages and downloads]
    Web --> Decoder[IDownloadDecoder]
    Decoder --> Documents
    Runner --> External[MCP session]
    Runner --> Observer[Progress observer]
```

Arrows show runtime calls. [ProjectBoundaryTests](../tests/SimpleAgent.Tests/Architecture/ProjectBoundaryTests.cs) and [DesktopBoundaryTests](../tests/SealBot.Tests/DesktopBoundaryTests.cs) check the build dependencies.

## Run and conversation lifetimes

1. A CLI invocation builds one host. Replay exits through the recording reader without registering model services. An evaluation shares its request ceiling across the batch.
2. SealBot creates its host on the first message. A new conversation clears the previous response ID and attachments. A successful MCP reconnection replaces the previous session. Closing the window disposes the connection and host.
3. [AgentRunner](../src/SimpleAgent.Logic/AgentRunner.cs) creates new limits, a document catalog, history and optional browser session for each task. The next turn sees files opened during the previous turn. Multiple calls in one response use the file selection advertised for that turn.
4. [RunHistory](../src/SimpleAgent.Logic/RunHistory.cs) allows one search retry after an empty failed search when a retry and final turn still fit. Unresolved checkpoints prevent completion. Transport failures preserve the HTTP status and do not trigger automatic resubmission.
5. [RunUsage](../src/SimpleAgent.Models/Runs/RunUsage.cs) totals completed model turns. An unreported count makes the total unknown. The evaluation observer also checks for requests without a completed response.

## Extending one boundary

- **New local operation** — declare availability in [ToolAvailability](../src/SimpleAgent.Models/Runs/ToolAvailability.cs), describe the provider schema in [Schemas](../src/SimpleAgent.OpenAI/Schemas), and register a handler in [Tools](../src/SimpleAgent.Tools). The public OpenAI Toolbox delegates to the same dispatcher for compatibility. Keep provider field names inside the protocol and argument adapters.
- **New attachment** — implement [IAttachmentFormat](../src/SimpleAgent.Documents/IAttachmentFormat.cs) and set its priority before the UTF-8 fallback. A decoder error ends selection. Explicitly decide whether archives and public downloads may contain that format. Local PDF OCR stays disabled for remote files and ZIP members.
- **New desktop card** — add a typed payload under [Data](../src/SealBot/Answers/Data), validate it in [WidgetParser](../src/SealBot/Answers/Parsing/WidgetParser.cs), and build the control in [AnswerWidget](../src/SealBot/Answers/AnswerWidget.cs). Unknown or malformed blocks stay readable as code. The public topic types retain their original namespace. Prompt text lives in [Prompts/v1](../src/SimpleAgent.Presentation/Prompts/v1).
- **New evaluation scenario** — use a scripted stream or typed client and fixed expectations. Keep live requests out of CI. The CLI smoke check uses an unlabelled row with a missing attachment to verify Python input and reporting without contacting the provider.

## Verification on Windows

Run the following commands at the repository root with .NET 10, Python 3 and PowerShell 7.

```powershell
dotnet build SimpleAgent.slnx -c Release
pwsh -File build/verify-rules.ps1
pwsh -File src/SimpleAgent/bin/Release/net10.0/playwright.ps1 install chromium --only-shell
dotnet test SimpleAgent.slnx -c Release --no-build --settings tests/coverage.runsettings --results-directory obj/coverage
pwsh -File build/verify-publish.ps1
```

[Offline verification](../.github/workflows/verify.yml) runs these checks on Windows. The browser tests use local fixtures. Coverage reports are separate for the two test hosts.
