using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SimpleAgent.Abstractions;
using SimpleAgent.Demo;
using SimpleAgent.Evaluation;
using SimpleAgent.Hosting;
using SimpleAgent.Logic;
using SimpleAgent.OpenAI;
using SimpleAgent.Terminal;
using SimpleAgent.Tools;
using Spectre.Console;
using Xunit;

namespace SimpleAgent.Tests;

internal static class ResponseFrames
{
    internal static object Call(string id, string name, string arguments) =>
        new { type = "function_call", call_id = id, name, arguments };

    internal static object Message(string text) =>
        new { type = "message", content = new[] { new { type = "output_text", text } } };

    internal static object EvaluationAnswer(string answer) => Message(JsonSerializer.Serialize(new { answer }));

    internal static string Complete(string id, params object[] output)
    {
        var response = new { id, output, usage = new { total_tokens = 7 } };
        var frame = new { type = "response.completed", response };
        return $"data: {JsonSerializer.Serialize(frame)}\n\n";
    }
}
