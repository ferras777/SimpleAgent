# Research tool policies

[README](../Readme.md) · [Policy implementation](../src/SimpleAgent.Logic/Policies/AgentPolicies.cs) · [Tests](../tests/SimpleAgent.Tests/Logic/PolicyTests.cs)

The CLI, SealBot and GAIA evaluator bind the same `SimpleAgent:AgentPolicies` options on startup.
The planner uses its own restricted Harness tools. Set environment variables before launching the host.

```powershell
$env:SimpleAgent__AgentPolicies__WebSearch = 'Deny'
$env:SimpleAgent__AgentPolicies__FileWrite = 'RequireApproval'
$env:SimpleAgent__AgentPolicies__ExternalMcp = 'RequireApproval'
$env:SimpleAgent__AgentPolicies__MaxToolCalls = '12'
dotnet run --project src/SimpleAgent -- ask --clarify --out summary.md "Write a short report on 14 times 23."
```

| Option | Target |
| --- | --- |
| `WebSearch` | Provider-hosted search. Both `Deny` and `RequireApproval` disable it because individual hosted searches cannot pause for review. |
| `WebRead` | Public document downloads, page readers, interactive browsing, archive web reads and entity lookups. |
| `FileRead` | Attachment and document tools including inspection, OCR, transcription, archive members and table queries. |
| `FileWrite` | Publication through the authorized report tool. A destination still requires `--out`. |
| `ExternalMcp` | All externally registered functions, independent of their names. |
| `MaxToolCalls` | Optional positive per-task ceiling shared by reported hosted searches and local dispatch attempts. |

`Allow` is the default and preserves existing restrictions. A server requiring approval still requires it.
`Deny` removes the capability and rejects requests for the omitted name. `RequireApproval` routes each
call through the framework approval mechanism. Use `--clarify` for interactive CLI decisions. A missing
approval channel denies the call. Approval applies to a single invocation including its arguments.

The provider receives the remaining hosted allowance. A provider exceeding it aborts the task.
Local dispatch consumes one slot per attempt including tool errors. The next call in the same batch
receives an error when the budget is spent. Rejected consent requests do not dispatch. Remaining model
turns may answer without tools. `SimpleAgent__MaxTurns` and `SimpleAgent__MaxTokens` remain independent.

These rules govern model tool dispatch. They do not prevent the host from loading an explicitly attached
file, writing requested logs or connecting a configured MCP server. An external function can perform its
own I/O. Use `ExternalMcp` to restrict it. For local-only document work, also pass `--no-web`.
