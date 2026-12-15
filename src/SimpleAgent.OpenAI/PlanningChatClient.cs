using System.ClientModel;
using System.Net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI.Responses;

namespace SimpleAgent.OpenAI;

/// <summary>Uses the shared provider with client-side history for non-streaming planning and review.</summary>
public sealed class PlanningChatClient : DelegatingChatClient
{
    /// <summary>Configures a per-call deadline on the host's provider.</summary>
    /// <param name="provider">The shared Responses chat client.</param>
    /// <param name="options">Validated model and timeout settings.</param>
    public PlanningChatClient(IChatClient provider, IOptions<OpenAiOptions> options) : base(provider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _responses = options.Value.ChatEndpoint is null;
        _timeout = TimeSpan.FromSeconds(options.Value.TimeoutSeconds);
    }

    /// <inheritdoc/>
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var request = options?.Clone() ?? new ChatOptions();
        if (request.ResponseFormat is ChatResponseFormatJson)
        {
            request.AdditionalProperties ??= [];
            request.AdditionalProperties[STRICT_SCHEMA] = true;
        }
        // Keep history local so compacted items cannot reappear through a server continuation.
#pragma warning disable OPENAI001
        if (_responses)
        {
            request.RawRepresentationFactory = _ => new CreateResponseOptions { StoredOutputEnabled = false };
        }
#pragma warning restore OPENAI001
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_timeout);
        try
        {
            var response = await base.GetResponseAsync(messages, request, deadline.Token);
#pragma warning disable OPENAI001
            if (response.RawRepresentation is ResponseResult result && result.Status != ResponseStatus.Completed)
            {
                throw new InvalidDataException("The stateless response did not complete.");
            }
#pragma warning restore OPENAI001
            return response;
        }
        catch (ClientResultException ex) when (ex.Status > 0)
        {
            throw ProviderFailure.ForStatus((HttpStatusCode)ex.Status);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("The stateless turn exceeded the model timeout.");
        }
    }

    /// <inheritdoc/>
    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This session requires a complete response per turn.");

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // The host owns the shared provider.
    }

    private const string STRICT_SCHEMA = "strict";
    private readonly bool _responses;
    private readonly TimeSpan _timeout;
}
