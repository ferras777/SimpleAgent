using System.Net;
using System.Text;
using NAudio.Wave;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Documents;
using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class AudioHandler : DelegatingHandler
{
    internal AudioHandler(HttpMessageHandler responses, HttpStatusCode status, string body) : base(responses)
    {
        _status = status;
        _body = body;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri!.AbsolutePath == "/v1/responses")
        {
            return await base.SendAsync(request, token);
        }

        Assert.Equal("https://api.openai.com/v1/audio/transcriptions", request.RequestUri.AbsoluteUri);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        var form = Assert.IsType<MultipartFormDataContent>(request.Content);
        Assert.Equal(2, form.Count());
        var file = form.Single(part => part.Headers.ContentDisposition!.FileName is not null);
        var model = form.Single(part => part.Headers.ContentDisposition!.Name!.Trim('"') == "model");
        Assert.Equal("gpt-transcribe", await model.ReadAsStringAsync(token));
        Assert.Equal("audio/wav", file.Headers.ContentType!.MediaType);
        Assert.Equal("voice-note.wav", file.Headers.ContentDisposition!.FileName!.Trim('"'));
        using var stream = new MemoryStream(await file.ReadAsByteArrayAsync(token));
        using var wave = new WaveFileReader(stream);
        Assert.Equal(1, wave.WaveFormat.Channels);
        Assert.InRange(wave.TotalTime.TotalSeconds, 6, 8);
        Uploads++;
        return new HttpResponseMessage(_status)
        {
            Content = new StringContent(_body, Encoding.UTF8, "application/json")
        };
    }

    internal int Uploads { get; private set; }
    private readonly HttpStatusCode _status;
    private readonly string _body;
}
