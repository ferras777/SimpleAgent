namespace SimpleAgent.Hosting;

/// <summary>Executes a user-selected note operation without initializing a provider.</summary>
/// <param name="Action">The local operation name.</param>
/// <param name="Kind">The classification for a new note.</param>
/// <param name="Value">The note text, search phrase or record ID.</param>
internal sealed record MemoryCommand(string Action, string? Kind, string? Value)
{
    internal static MemoryCommand Parse(string[] args) => args switch
    {
        ["add", "fact" or "episode", var text] => new("add", args[1], text),
        ["list"] => new("list", null, null),
        ["search", var query] when !string.IsNullOrWhiteSpace(query) => new("search", null, query),
        ["forget", var id] when long.TryParse(id, out long number) && number > 0 => new("forget", null, id),
        _ => throw new ArgumentException("Use memory PROFILE add fact|episode TEXT, list, search QUERY or forget ID.")
    };

    internal IEnumerable<string> Run(IMemoryStore store) => Action switch
    {
        "add" => [$"Saved note {store.Add(Kind!, Value!)}."],
        "forget" => [store.Forget(long.Parse(Value!)) ? "Note removed." : "No matching note."],
        _ => store.List(Value)
    };
}
