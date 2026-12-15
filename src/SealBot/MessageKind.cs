namespace SealBot;

/// <summary>Keeps user text, notices and execution failures separate from model-supplied Markdown.</summary>
internal enum MessageKind { User, Answer, Notice, Error }
