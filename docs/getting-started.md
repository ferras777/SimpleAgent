# Get started

[README](../Readme.md) · [Tool guide](agent-tools.md) · [CLI reference](cli-reference.md)

## Windows x64 download

Choose a [3.0.0 release archive](https://github.com/ntulenev/SimpleAgent/releases/tag/v3.0.0)
and download `SHA256SUMS.txt`. SealBot requires the .NET 10 Windows Desktop Runtime.
The SimpleAgent CLI requires the .NET 10 Runtime.

1. In PowerShell, compare `Get-FileHash .\*.zip -Algorithm SHA256` with the matching
   entries in `SHA256SUMS.txt`.
2. Extract each ZIP into its own folder, including `.playwright`. Start `SealBot.exe`
   or run `.\SimpleAgent.exe demo --plain` in the CLI folder for an offline example.
3. For live questions, [configure a provider](providers.md). Keep your key outside the app folder.

When upgrading, stop the worker and back up your profile and job store together.
Keep the previous binaries in a separate directory. Settings and SQLite schema are
unchanged from RC2. To roll back, restore the matching backup and binaries.
See [compatibility notes](release-readiness.md#compatibility-notes).

## Run the desktop app or CLI

Install the .NET 10 SDK and run either command from the repository root. Set `OPENAI_API_KEY` for live questions in either interface. [API key setup](#ask-a-live-question)

| Interface | Command | What opens |
| --- | --- | --- |
| **SealBot UI** (Windows) | `dotnet run --project src/SealBot` | A WPF chat with file attachments, MCP connections and a live view of each step. |
| **SimpleAgent CLI** | `dotnet run --project src/SimpleAgent -- demo` | An offline terminal demo. Use `ask "your question"` in place of `demo` for a live run. |

## Try the inspector

The live CLI trace shows each model request, the tools it calls and the evidence they return. Each run ends with the answer, cited sources, elapsed time and reported token usage.

The first run restores packages from NuGet. Run the demo from the repository root.

```sh
dotnet run --project src/SimpleAgent -- demo
```

The example asks how many prints a gallery needs for 12 portraits of each Martian moon. The demo replays two bundled Responses event streams, runs the actual decimal calculator and checks its result before releasing the second response. An interactive terminal plays back the search events at a readable pace. The demo works without an API account or network access after restore. [NASA’s Mars moons reference](https://science.nasa.gov/mars/moons/)

![Animated terminal recording of the offline demo, from a Mars moons search through a calculator call to the answer of 24 prints.](run-inspector.gif)

## Ask a live question

Set `OPENAI_API_KEY` in the current shell using a project key with Responses API access. Live runs use the configured OpenAI account. [OpenAI developer quickstart](https://developers.openai.com/api/docs/quickstart)

**PowerShell 7**

```powershell
$env:OPENAI_API_KEY = Read-Host "OpenAI API key" -MaskInput
```

**Bash**

```bash
read -rsp 'OpenAI API key: ' OPENAI_API_KEY
echo
export OPENAI_API_KEY
```

Run a live question from the same shell.

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/observations.csv --no-web "Compare East and North."
```

For other endpoints, see [model providers](providers.md). For more examples, see the [tool guide](agent-tools.md).

### Let the agent ask for clarification

Pass `--clarify` to let the agent ask one focused question if it needs a decision or a source it could not find.

The same flag enables interactive MCP approvals in the CLI. SealBot uses the chat input.
An MCP call requires confirmation unless the server marks it read-only without a destructive hint.
Set `"requireApproval": true` inside a server entry to confirm **every** call, including reads.
Server annotations are advisory. Connect only to trusted servers and restrict their allowed tools.
Review the tool name and arguments, then type `yes` to authorize that single invocation.
Other replies, end of input and runs without a channel deny the operation. Only the decision reaches the model.
The terminal shows the question and reads one line from stdin. The next model turn receives your reply
and continues the original task with the evidence it already collected.

```powershell
dotnet run --project src/SimpleAgent -- ask --no-web --clarify "I need one net sales figure from the annual report for my form. The 2023 report lists 180 and the 2024 report lists 240. I can tell you which year the form requires."
```

Reply `2024` to select the second report and get `240`. Press Enter to skip, or Ctrl+C to cancel. A skipped reply or
closed stdin is reported to the model as unavailable input. The option applies to `ask` and uses the
same model-turn budget. Recordings show the question and whether a reply was received. The final answer
can include information from your reply.
