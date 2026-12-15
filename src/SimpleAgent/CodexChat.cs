using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace SimpleAgent;

/// <summary>Runs a text conversation through the local Codex App Server.</summary>
internal sealed class CodexChat : IDisposable
{
    internal CodexChat()
    {
    }

    internal CodexChat(TextReader input, TextWriter output, Action<Uri>? openBrowser = null)
    {
        _input = input;
        _output = output;
        _openBrowser = openBrowser ?? OpenBrowser;
    }

    internal string? Account { get; private set; }
    internal string? Plan { get; private set; }

    internal async Task<string> LoginAsync(CancellationToken token) =>
        await CheckAccountAsync(token, true) ?? throw new InvalidOperationException("ChatGPT sign-in failed.");

    internal async Task LogoutAsync(CancellationToken token)
    {
        if (await CheckAccountAsync(token) is not null)
        {
            await CallAsync("account/logout", new { }, token);
        }

        Account = Plan = null;
        Dispose();
    }

    internal async Task<string?> CheckAccountAsync(CancellationToken token, bool interactive = false)
    {
        if (!_initialized)
        {
            if (_input is null)
            {
                _server = StartServer();
                _input = _server.StandardOutput;
                _output = _server.StandardInput;
            }
            await CallAsync("initialize", new { clientInfo = new { name = "simpleagent", version = "1.0" } }, token);
            await WriteAsync(new { method = "initialized" }, token);
            _initialized = true;
        }

        var account = (await CallAsync("account/read", new { refreshToken = false }, token)).GetProperty("account");
        Account = Plan = null;
        if (!interactive && account.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (account.ValueKind == JsonValueKind.Null)
        {
            var login = await CallAsync("account/login/start", new { type = "chatgpt" }, token);
            var url = new Uri(login.GetProperty("authUrl").GetString()!);
            if (url.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("Expected HTTPS for ChatGPT sign-in.");
            }

            _openBrowser(url);
            var result = await ReceiveAsync(null, "account/login/completed", token);
            if (!result.GetProperty("success").GetBoolean())
            {
                throw new InvalidOperationException("ChatGPT sign-in failed. Please try again.");
            }

            account = (await CallAsync("account/read", new { refreshToken = false }, token)).GetProperty("account");
        }

        if (account.ValueKind != JsonValueKind.Object || account.GetProperty("type").GetString() != "chatgpt")
        {
            throw new InvalidOperationException("A ChatGPT subscription login is required.");
        }

        Plan = account.GetProperty("planType").GetString();
        Account = account.GetProperty("email").GetString();
        return Account + " · " + Plan;
    }

    internal async Task<List<ChatModel>> ModelsAsync(CancellationToken token)
    {
        List<ChatModel> models = [];
        string? cursor = null;
        do
        {
            var page = await CallAsync("model/list", new { cursor, includeHidden = false }, token);
            foreach (var item in page.GetProperty("data").EnumerateArray())
            {
                if (item.TryGetProperty("hidden", out var hidden) && hidden.GetBoolean())
                {
                    continue;
                }

                var levels = item.TryGetProperty("supportedReasoningEfforts", out var options)
                    && options.ValueKind == JsonValueKind.Array
                    ? options.EnumerateArray().Select(o => o.GetProperty("reasoningEffort").GetString()!)
                        .Where(level => !string.IsNullOrWhiteSpace(level)).Distinct().ToArray()
                    : [];
                models.Add(new ChatModel(item.GetProperty("model").GetString()!,
                    item.GetProperty("displayName").GetString()!, item.GetProperty("isDefault").GetBoolean())
                {
                    Efforts = levels,
                    DefaultEffort = item.TryGetProperty("defaultReasoningEffort", out var level)
                        ? level.GetString() : null
                });
            }

            cursor = page.TryGetProperty("nextCursor", out var next) ? next.GetString() : null;
        }
        while (!string.IsNullOrEmpty(cursor));

        return models;
    }

    internal async Task<List<ChatLimit>> LimitsAsync(CancellationToken token)
    {
        var result = await CallAsync("account/rateLimits/read", new { }, token);
        var limits = result.GetProperty("rateLimits");
        List<ChatLimit> windows = [];
        foreach (string key in new[] { "primary", "secondary" })
        {
            if (!limits.TryGetProperty(key, out var window) || window.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            int? minutes = window.TryGetProperty("windowDurationMins", out var duration)
                && duration.ValueKind == JsonValueKind.Number ? duration.GetInt32() : null;
            DateTimeOffset? reset = window.TryGetProperty("resetsAt", out var timestamp)
                && timestamp.ValueKind == JsonValueKind.Number
                ? DateTimeOffset.FromUnixTimeSeconds(timestamp.GetInt64()) : null;
            windows.Add(new ChatLimit(minutes, Math.Clamp(FULL_PERCENT - window.GetProperty("usedPercent").GetDouble(),
                0, FULL_PERCENT), reset));
        }

        return windows;
    }

    internal async Task<string> SendAsync(string text, CancellationToken token, string? model = null,
        string? effort = null)
    {
        await LoginAsync(token);
        if (_thread is null)
        {
            var start = await CallAsync("thread/start", new
            {
                ephemeral = true,
                sandbox = "read-only",
                approvalPolicy = "never",
                baseInstructions = "Answer as a text chat assistant. Do not use tools or inspect local files.",
                config = new Dictionary<string, object>
                {
                    ["web_search"] = "disabled",
                    ["features.shell_tool"] = false
                }
            }, token);
            _thread = start.GetProperty("thread").GetProperty("id").GetString();
        }

        var request = new Dictionary<string, object?>
        {
            ["threadId"] = _thread,
            ["input"] = new[] { new { type = "text", text } }
        };
        if (model is not null)
        {
            request["model"] = model;
        }

        if (effort is not null)
        {
            request["effort"] = effort;
        }

        await CallAsync("turn/start", request, token);
        return await ReadAnswerAsync(token);
    }

    private async Task<string> ReadAnswerAsync(CancellationToken token)
    {
        string? answer = null;
        while (true)
        {
            var message = await ReceiveAsync(null, null, token);
            var data = message.GetProperty("params");
            if (message.GetProperty("method").GetString() == "item/completed")
            {
                var item = data.GetProperty("item");
                if (item.GetProperty("type").GetString() == "agentMessage")
                {
                    answer = item.GetProperty("text").GetString();
                }
            }
            else
            {
                var turn = data.GetProperty("turn");
                if (turn.GetProperty("status").GetString() != "completed")
                {
                    throw new InvalidOperationException(turn.TryGetProperty("error", out var error)
                        && error.ValueKind == JsonValueKind.Object ? error.GetProperty("message").GetString()
                        : "Codex turn interrupted.");
                }

                return answer ?? throw new InvalidOperationException("Codex returned no text.");
            }
        }
    }

    private async Task<JsonElement> CallAsync(string method, object parameters, CancellationToken token)
    {
        int id = ++_id;
        await WriteAsync(new { id, method, @params = parameters }, token);
        return await ReceiveAsync(id, null, token);
    }

    private Task WriteAsync(object message, CancellationToken token) =>
        _output!.WriteLineAsync(JsonSerializer.Serialize(message).AsMemory(), token);

    private async Task<JsonElement> ReceiveAsync(int? id, string? notification, CancellationToken token)
    {
        while (await _input!.ReadLineAsync().WaitAsync(token) is { } line)
        {
            var message = JsonSerializer.Deserialize<JsonElement>(line);
            if (message.TryGetProperty("id", out var key))
            {
                if (message.TryGetProperty("method", out _))
                {
                    throw new InvalidOperationException("Tool requests are unavailable in text chat.");
                }

                if (key.GetInt32() == id)
                {
                    if (message.TryGetProperty("error", out var error))
                    {
                        throw new InvalidOperationException(error.GetProperty("message").GetString());
                    }

                    return message.GetProperty("result");
                }
            }
            else if (id is null && message.TryGetProperty("method", out var name))
            {
                if (notification is null && name.GetString() is "item/completed" or "turn/completed")
                {
                    return message;
                }

                if (name.GetString() == notification)
                {
                    return message.GetProperty("params");
                }
            }
        }

        throw new IOException("Codex App Server exited. Check your Codex CLI installation.");
    }

    private static void OpenBrowser(Uri url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException("Could not open the browser for ChatGPT sign-in.");
        }
    }

    private static Process StartServer()
    {
        string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SimpleAgent", "Codex");
        var info = new ProcessStartInfo("codex", "app-server")
        {
            WorkingDirectory = Directory.CreateDirectory(Path.Combine(home, "chat")).FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8
        };
        info.Environment["CODEX_HOME"] = home;
        info.Environment.Remove("OPENAI_API_KEY");
        info.Environment.Remove("CODEX_API_KEY");
        try
        {
            return Process.Start(info)!;
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException("Install Codex CLI and make codex available on PATH.");
        }
    }

    /// <summary>Stops the local process and ends the temporary conversation.</summary>
    public void Dispose()
    {
        using var server = _server;
        _server = null;
        _initialized = false;
        _input = null;
        _output = null;
        _thread = null;
        if (server is { HasExited: false })
        {
            server.Kill(entireProcessTree: true);
        }
    }

    private const int FULL_PERCENT = 100;
    private readonly Action<Uri> _openBrowser = OpenBrowser;
    private TextReader? _input;
    private TextWriter? _output;
    private bool _initialized;
    private Process? _server;
    private string? _thread;
    private int _id;
}

/// <summary>A Codex model available in the selection menu.</summary>
/// <param name="Id">Model identifier sent with each turn.</param>
/// <param name="Name">Display name.</param>
/// <param name="Default">Whether the server selects this model by default.</param>
internal sealed record ChatModel(string Id, string Name, bool Default)
{
    internal string[] Efforts { get; init; } = [];
    internal string? DefaultEffort { get; init; }
}

/// <summary>Remaining Codex usage for one time window.</summary>
/// <param name="Minutes">Window length in minutes.</param>
/// <param name="Remaining">Percentage remaining.</param>
/// <param name="Reset">Time when the limit resets.</param>
internal sealed record ChatLimit(int? Minutes, double Remaining, DateTimeOffset? Reset);
