# MCP servers

[README](../Readme.md) · [Getting started](getting-started.md) · [Tool guide](agent-tools.md)

## Connect MCP tools

Pass a local JSON file with `--mcp-config` on an `ask` run. Keep the file outside the repository. The CLI
accepts absolute paths and paths relative to the current directory. Git ignores files named `mcp.local.json`.
The two sample servers work entirely on the values passed in each tool call.

### Run the stdio example

Build `ResearchMcp` from the repository root.

```powershell
dotnet build src/ResearchMcp
```

Save this configuration as `mcp.local.json` in your private directory. The agent starts the server
and closes it when the run ends. The DLL path here is relative to the directory you run the agent from.

```json
{
  "mcpServers": {
    "research": {
      "command": "dotnet",
      "args": ["src/ResearchMcp/bin/Debug/net10.0/ResearchMcp.dll"],
      "tools": ["geo_distance", "weekday_counts", "rank_frequencies"]
    }
  }
}
```

| Tool | Research task |
| --- | --- |
| `geo_distance` | Estimate the great-circle distance in kilometers after collecting two sets of coordinates. [Spherical distance model](https://geopy.readthedocs.io/en/stable/#calculating-distance) |
| `weekday_counts` | Count occurrences of each weekday over an inclusive date range, including leap days. |
| `rank_frequencies` | Find the most frequent names or labels across observations, with optional case folding and a result limit. |

```powershell
dotnet run --project src/SimpleAgent -- ask "How many Fridays fell between February 28 and March 13, 2024, inclusive?" --mcp-config "$env:USERPROFILE\.simpleagent\mcp.local.json" --no-web
```

### Run the Streamable HTTP example

Start the ASP.NET Core server in a separate terminal. It listens on the loopback interface at
`http://127.0.0.1:5072/mcp`.

```powershell
dotnet run --project src/ResearchMcp.Http
```

Use the following configuration for HTTP. To use both servers in one run, include both
`research` and `research_http` under `mcpServers`.

```json
{
  "mcpServers": {
    "research_http": {
      "url": "http://127.0.0.1:5072/mcp",
      "tools": ["compare_lists", "summarize_numbers"]
    }
  }
}
```

| Tool | Research task |
| --- | --- |
| `compare_lists` | Compare two source lists and report shared labels and labels unique to each source. |
| `summarize_numbers` | Calculate the count, minimum, maximum, mean and median of measurements in the same unit. |

```powershell
dotnet run --project src/SimpleAgent -- ask "Compare York and Leeds with leeds and Hull, ignoring case. Which stops occur only in the second list?" --mcp-config "$env:USERPROFILE\.simpleagent\mcp.local.json" --no-web
```

### Connect another server

Use a `command` and optional `args` for stdio, or a `url` for Streamable HTTP. HTTP supports HTTPS
endpoints and loopback HTTP. Omit the `tools` array to offer all tools that the server reports.

```json
{
  "mcpServers": {
    "orders": {
      "url": "https://mcp.example.com/mcp",
      "headers": { "Authorization": "Bearer ${ORDERS_MCP_TOKEN}" },
      "tools": ["lookup_order"]
    }
  }
}
```

Set the referenced environment variables in the current shell. The agent expands `${NAME}` in
`headers` and `env` and keeps connection settings local. A stdio server receives the SDK's default
environment allowlist plus the variables selected in `env`.

The agent sends text and structured tool results to the model. `--no-web` disables the built-in web
tools. MCP stays available when explicitly configured.
