namespace SimpleAgent.Models.Documents;

/// <summary>A bounded, untrusted passage from a user-selected knowledge base.</summary>
/// <param name="Document">Source filename without its directory.</param>
/// <param name="Location">Page, Word paragraph or text offset within the source.</param>
/// <param name="Text">The literal matched text and its surrounding context.</param>
public sealed record KnowledgePassage(string Document, string Location, string Text);
