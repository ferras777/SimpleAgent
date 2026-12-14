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

internal sealed class WaitingHandler : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken token)
    {
        Started.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, token);
        throw new InvalidOperationException("The delay should end through cancellation.");
    }

    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
