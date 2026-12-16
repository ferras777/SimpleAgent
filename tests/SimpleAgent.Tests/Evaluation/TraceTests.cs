using System.Net.Http.Headers;
using AutonomousPilot;
using Xunit;

namespace SimpleAgent.Tests;

public sealed class TraceTests : IDisposable
{
    [Fact]
    public async Task ReplaysOnlyTheExactSequenceIncludingToolOutputsAsync()
    {
        var sender = new ScriptedHandler("event one", "event two");
        using var recording = new TraceTransport(_directory.FullName, sender);
        using var client = Client(recording);
        await SendAsync(client, """{"input":"read"}""");
        await SendAsync(client, """{"output":"17"}""");
        recording.Complete(_directory.FullName, new { accepted = true });
        Assert.DoesNotContain("private-header", File.ReadAllText(Path.Combine(_directory.FullName, "responses.json")));
        using var trace = new TraceTransport(_directory.FullName, null);
        using var replay = Client(trace);
        Assert.Equal("event one", await SendAsync(replay, """{"input":"read"}"""));
        Assert.Equal("event two", await SendAsync(replay, """{"output":"17"}"""));
        trace.Complete(Output(), new { accepted = true });
        Assert.Throws<InvalidDataException>(() => trace.Complete(Output(), new { accepted = false }));
        await Assert.ThrowsAsync<InvalidDataException>(() => SendAsync(replay, "{}"));
        using var changed = new TraceTransport(_directory.FullName, null);
        using var alternate = Client(changed);
        Assert.Throws<InvalidDataException>(() => changed.Complete(Output(), new { accepted = true }));
        await SendAsync(alternate, """{"input":"read"}""");
        await Assert.ThrowsAsync<InvalidDataException>(() => SendAsync(alternate, """{"output":"18"}"""));
        Assert.Throws<InvalidDataException>(() => changed.Complete(Output(), new { accepted = true }));
        Assert.Equal(2, sender.Requests.Count);
    }

    [Fact]
    public async Task FasterParallelBranchWaitsForItsOwnFrameAsync()
    {
        var sender = new ScriptedHandler("west response", "east response");
        using var recording = new TraceTransport(_directory.FullName, sender);
        using var client = Client(recording);
        await SendAsync(client, """{"input":"west"}""");
        await SendAsync(client, """{"input":"east"}""");
        recording.Complete(_directory.FullName, new { accepted = true });
        using var trace = new TraceTransport(_directory.FullName, null, parallel: true);
        using var replay = Client(trace);
        var east = SendAsync(replay, """{"input":"east"}""");
        Assert.False(east.IsCompleted);
        Assert.Equal("west response", await SendAsync(replay, """{"input":"west"}"""));
        Assert.Equal("east response", await east);
        trace.Complete(Output(), new { accepted = true });
        using var serial = new TraceTransport(_directory.FullName, null);
        using var alternate = Client(serial);
        await Assert.ThrowsAsync<InvalidDataException>(() => SendAsync(alternate, """{"input":"east"}"""));
        using var changed = new TraceTransport(_directory.FullName, null, parallel: true);
        using var divergent = Client(changed);
        var waiting = SendAsync(divergent, """{"input":"east"}""");
        await Assert.ThrowsAsync<InvalidDataException>(() => SendAsync(divergent, """{"input":"other"}"""));
        await Assert.ThrowsAsync<InvalidDataException>(() => waiting);
        Assert.Throws<InvalidDataException>(() => changed.Complete(Output(), new { accepted = true }));
    }

    private string Output() => _directory.CreateSubdirectory(Guid.NewGuid().ToString()).FullName;

    private static HttpClient Client(TraceTransport handler)
    {
        var client = new HttpClient(handler, disposeHandler: false);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "private-header");
        return client;
    }

    private static async Task<string> SendAsync(HttpClient client, string body)
    {
        using var content = new StringContent(body);
        using var response = await client.PostAsync("https://api.openai.com/v1/responses", content);
        return await response.Content.ReadAsStringAsync();
    }

    public void Dispose() => _directory.Delete(true);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();
}
