using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace SimpleAgent.Hosting;

/// <summary>Stores bounded local notes with parameterized SQLite queries and profile-scoped deletion.</summary>
internal sealed class MemoryStore : IMemoryStore
{
    /// <summary>Captures the profile without opening the database until the first operation.</summary>
    /// <param name="options">Validated memory settings for the current host.</param>
    public MemoryStore(IOptions<MemoryOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    /// <inheritdoc/>
    public long Add(string kind, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (kind is not ("fact" or "episode") || text.Length > MAX_LENGTH)
        {
            throw new ArgumentException($"Choose fact or episode and supply at most {MAX_LENGTH} characters.");
        }
        return Execute(command =>
        {
            command.CommandText = """
                INSERT INTO notes(profile, kind, body)
                SELECT $profile, $kind, $body
                WHERE (SELECT COUNT(*) FROM notes WHERE profile=$profile) < $capacity
                RETURNING id
                """;
            command.Parameters.AddWithValue("$kind", kind);
            command.Parameters.AddWithValue("$body", text);
            command.Parameters.AddWithValue("$capacity", CAPACITY);
            return command.ExecuteScalar() is long id ? id :
                throw new InvalidOperationException("Memory profile is full. Forget an entry first.");
        });
    }

    /// <inheritdoc/>
    public bool Forget(long id) => Execute(command =>
    {
        command.CommandText = "DELETE FROM notes WHERE profile=$profile AND id=$id";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() != 0;
    });

    /// <inheritdoc/>
    public IReadOnlyList<string> List(string? query) => Read()
        .Where(note => query is null || note.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
        .Select(note => $"{note.Id} [{note.Kind}] {note.Text}").ToArray();

    /// <inheritdoc/>
    public IReadOnlyList<string> Recall(string question)
    {
        if (_options.MemoryProfile is null)
        {
            return [];
        }
        var words = Terms(question);
        return Read().Select(note => (note, score: Terms(note.Text).Count(words.Contains)))
            .Where(item => item.score > 0)
            .OrderByDescending(item => item.score)
            .ThenByDescending(item => item.note.Id)
            .Take(RECALL_LIMIT)
            .Select(item => $"[{item.note.Kind}] {item.note.Text}").ToArray();
    }

    private static HashSet<string> Terms(string text) => _terms.Matches(text).Select(m => m.Value)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private List<(long Id, string Kind, string Text)> Read() => Execute(command =>
    {
        command.CommandText = "SELECT id,kind,body FROM notes WHERE profile=$profile ORDER BY id DESC LIMIT $capacity";
        command.Parameters.AddWithValue("$capacity", CAPACITY);
        using var rows = command.ExecuteReader();
        var result = new List<(long, string, string)>();
        while (rows.Read())
        {
            result.Add((rows.GetInt64(0), rows.GetString(1), rows.GetString(BODY_COLUMN)));
        }
        return result;
    });

    private T Execute<T>(Func<SqliteCommand, T> operation)
    {
        string profile = _options.MemoryProfile ?? throw new InvalidOperationException("Select a memory profile.");
        Directory.CreateDirectory(_options.Root);
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(_options.Root, DATABASE), Pooling = false
        };
        try
        {
            using var db = new SqliteConnection(settings.ConnectionString);
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = """
                PRAGMA secure_delete=ON;
                CREATE TABLE IF NOT EXISTS notes(
                    id INTEGER PRIMARY KEY AUTOINCREMENT, profile TEXT NOT NULL, kind TEXT NOT NULL, body TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS profile_notes ON notes(profile,id);
                """;
            command.ExecuteNonQuery();
            command.Parameters.AddWithValue("$profile", profile);
            return operation(command);
        }
        catch (SqliteException error)
        {
            throw new IOException("Cannot access the local memory database.", error);
        }
    }

    private const string DATABASE = "notes-v1.sqlite";
    private const int BODY_COLUMN = 2;
    private const int MAX_LENGTH = 512;
    private const int CAPACITY = 1_000;
    private const int RECALL_LIMIT = 4;
    private static readonly Regex _terms = new(@"[\p{L}\p{N}]{3,}", RegexOptions.NonBacktracking);
    private readonly MemoryOptions _options;
}
