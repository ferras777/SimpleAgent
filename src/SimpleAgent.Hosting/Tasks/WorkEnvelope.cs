namespace SimpleAgent.Hosting;

/// <summary>Untrusted step response before source matching.</summary>
/// <param name="Answer">Markdown result.</param>
/// <param name="Claims">Reported findings.</param>
/// <param name="Conflicts">Conflicting facts.</param>
/// <param name="Assumptions">Unverified assumptions.</param>
/// <param name="Questions">Open questions.</param>
internal sealed record WorkEnvelope(string Answer, WorkAssertion[] Claims, string[] Conflicts, string[] Assumptions,
    string[] Questions);
