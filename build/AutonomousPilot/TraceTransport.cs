using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace AutonomousPilot;

/// <summary>Records synthetic pilot responses or serves an exact sequence with no network fallback.</summary>
internal sealed class TraceTransport : HttpMessageHandler
{
    internal TraceTransport(string store, HttpMessageHandler? sender)
    {
        _store = store;
        if (sender is null)
        {
            _expected = JsonSerializer.Deserialize<TraceFrame[]>(File.ReadAllBytes(Path.Combine(store, EXCHANGES)))
                ?? throw new InvalidDataException("Missing trace.");
        }
        else
        {
            _sender = new HttpMessageInvoker(sender);
        }
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        int slot = Interlocked.Increment(ref _count) - 1;
        var bytes = await request.Content!.ReadAsByteArrayAsync(token);
        string digest = Convert.ToHexString(SHA256.HashData(bytes));
        if (_sender is null)
        {
            if (slot >= _expected.Length || _expected[slot].Fingerprint != digest)
            {
                _mismatch = true;
                throw new InvalidDataException($"Replay diverged at request {slot + 1}.");
            }
            var frame = _expected[slot];
            var content = new ByteArrayContent(frame.Body);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(frame.MediaType);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }
        var result = await _sender.SendAsync(request, token);
        if (!result.IsSuccessStatusCode)
        {
            return result;
        }
        try
        {
            var body = await result.Content.ReadAsByteArrayAsync(token);
            string media = result.Content.Headers.ContentType?.ToString() ?? JSON;
            lock (_frames)
            {
                _frames.Add(slot, new TraceFrame(digest, media, body));
            }
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    internal void Complete(string output, object observations)
    {
        if (_sender is null)
        {
            if (_mismatch || _count != _expected.Length)
            {
                throw new InvalidDataException("Replay request mismatch or unused responses.");
            }
        }
        else
        {
            if (_count != _frames.Count)
            {
                throw new InvalidDataException("Interrupted transport. Recording is incomplete.");
            }
            Save(Path.Combine(output, EXCHANGES), JsonSerializer.SerializeToUtf8Bytes(_frames.Values));
        }
        byte[] current = JsonSerializer.SerializeToUtf8Bytes(observations);
        Save(Path.Combine(output, STATE), current);
        if (_sender is null && !File.ReadAllBytes(Path.Combine(_store, STATE)).SequenceEqual(current))
        {
            throw new InvalidDataException("Replay changed the observed tools, validation decision or saved state.");
        }
    }

    private static void Save(string path, byte[] bytes)
    {
        using var file = File.Open(path, FileMode.CreateNew);
        file.Write(bytes);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _sender?.Dispose();
        }
        base.Dispose(disposing);
    }

    private const string EXCHANGES = "responses.json";
    private const string STATE = "observations.json";
    private const string JSON = "application/json";
    private readonly string _store;
    private readonly HttpMessageInvoker? _sender;
    private readonly TraceFrame[] _expected = [];
    private readonly SortedDictionary<int, TraceFrame> _frames = [];
    private volatile bool _mismatch;
    private int _count;
}
