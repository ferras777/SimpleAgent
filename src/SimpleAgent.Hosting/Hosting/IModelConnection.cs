namespace SimpleAgent.Hosting;

/// <summary>Shares a single HTTP budget between inference and transcription.</summary>
internal interface IModelConnection
{
    HttpClient Http { get; }
}
