namespace AutonomousPilot;

/// <summary>One Responses exchange without authorization, request headers or cookies.</summary>
/// <param name="Fingerprint">Digest of the exact request body, including all submitted tool results.</param>
/// <param name="MediaType">Content type required by the provider parser.</param>
/// <param name="Body">Original response bytes, including any tool calls.</param>
internal sealed record TraceFrame(string Fingerprint, string MediaType, byte[] Body);
