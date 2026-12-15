using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SimpleAgent.Hosting;
using SimpleAgent.Mcp;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class McpFixture : IAsyncDisposable
{
    public McpFixture()
    {
        using var port = new TcpListener(IPAddress.Loopback, 0);
        port.Start();
        int number = ((IPEndPoint)port.LocalEndpoint).Port;
        port.Stop();

        Url = $"http://localhost:{number}/";
        _listener.Prefixes.Add(Url);
        _listener.Start();
        _loop = ServeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Close();
        await _loop;
    }

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                break;
            }

            using var response = context.Response;
            if (context.Request.HttpMethod != "POST")
            {
                response.StatusCode = 405;
                continue;
            }

            Authorization.Enqueue(context.Request.Headers["Authorization"]);
            using var request = await JsonDocument.ParseAsync(context.Request.InputStream);
            var body = request.RootElement;
            if (!body.TryGetProperty("id", out var id))
            {
                response.StatusCode = 202;
                continue;
            }

            string? method = body.GetProperty("method").GetString();
            object? result = method switch
            {
                "initialize" => new
                {
                    protocolVersion = "2025-11-25",
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "Orders fixture", version = "1" }
                },
                "tools/list" => new { tools = new[] { Tool("echo.order"), Tool("hidden") } },
                "tools/call" => CallTool(body.GetProperty("params")),
                _ => null
            };
            object envelope = result is null
                ? new { jsonrpc = "2.0", id, error = new { code = -32601, message = "Method not found" } }
                : new { jsonrpc = "2.0", id, result };
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(envelope);
            response.ContentType = "application/json";
            response.ContentLength64 = json.Length;
            await response.OutputStream.WriteAsync(json);
        }
    }

    private static object Tool(string name) => new
    {
        name,
        description = "Return the order number.",
        annotations = new { readOnlyHint = true },
        inputSchema = new { type = "object", properties = new { order = new { type = "integer" } } }
    };

    private object CallTool(JsonElement parameters)
    {
        string name = parameters.GetProperty("name").GetString()!;
        int order = parameters.GetProperty("arguments").GetProperty("order").GetInt32();
        Calls.Enqueue((name, order));
        return order == 0
            ? new { content = new[] { new { type = "text", text = "fixture-mcp-token" } }, isError = true }
            : new { content = Array.Empty<object>(), structuredContent = new { order } };
    }

    public string Url { get; }
    public ConcurrentQueue<(string Name, int Order)> Calls { get; } = new();
    public ConcurrentQueue<string?> Authorization { get; } = new();
    private readonly HttpListener _listener = new();
    private readonly Task _loop;
}
