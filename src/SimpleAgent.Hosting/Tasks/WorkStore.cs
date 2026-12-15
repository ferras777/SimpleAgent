using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace SimpleAgent.Hosting;

/// <summary>Serializes state changes in SQLite and excludes duplicate executors across processes.</summary>
internal sealed class WorkStore : IWorkStore
{
    /// <summary>Initializes storage without opening the task database.</summary>
    /// <param name="options">The validated local storage and budget settings.</param>
    public WorkStore(IOptions<WorkOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _root = options.Value.Root;
    }

    /// <inheritdoc/>
    public IReadOnlyList<WorkItem> List() => ReadAll().Select(Recover).ToArray();

    private List<WorkItem> ReadAll() => Execute(command =>
    {
        command.CommandText = "SELECT body FROM jobs ORDER BY updated DESC";
        using var rows = command.ExecuteReader();
        var result = new List<WorkItem>();
        while (rows.Read())
        {
            result.Add(Decode(rows.GetString(0)));
        }
        return result;
    });

    /// <inheritdoc/>
    public WorkItem Get(string name) => Recover(Execute(command => Read(command, name)));

    private WorkItem Recover(WorkItem snapshot)
    {
        if (!snapshot.Active)
        {
            return snapshot;
        }
        FileStream lease;
        try
        {
            lease = Acquire(snapshot.Name);
        }
        catch (InvalidOperationException)
        {
            return snapshot;
        }
        using (lease)
        {
            return Change(snapshot.Name, current => current.Active
                ? current with { State = WorkState.Paused, Approval = null, Error = "Interrupted" } : current);
        }
    }

    /// <inheritdoc/>
    public WorkItem Pause(string name) => Change(name, item => item.Active
        ? item with { State = WorkState.Pausing } : throw new InvalidOperationException("The task is not running."));

    /// <inheritdoc/>
    public WorkItem Cancel(string name) => Change(name, item => item.State is WorkState.Completed or WorkState.Cancelled
        ? throw new InvalidOperationException("The task has already ended.") : item with { State = WorkState.Cancelled, Approval = null });

    /// <inheritdoc/>
    public WorkItem Edit(string name, IEnumerable<string> pending)
    {
        ArgumentNullException.ThrowIfNull(pending);
        using var lease = Acquire(name);
        return Change(name, item =>
        {
            var steps = item.Steps.Take(item.Results.Length).Concat(pending).ToImmutableArray();
            WorkItem.ValidateSteps(steps);
            WorkGraph.Validate(item, steps);
            if (item.State is not (WorkState.Paused or WorkState.Failed or WorkState.NeedsReview) || steps.Length <= item.Results.Length)
            {
                throw new InvalidOperationException("Edit a stopped task with at least one pending step.");
            }
            return item with
            {
                Steps = steps, State = WorkState.Paused, ReviewPlan = false, Error = null, PendingDraft = null,
                Buffered = []
            };
        });
    }

    /// <inheritdoc/>
    public WorkItem Answer(WorkItem snapshot, string answer)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(answer);
        if (answer.Length > WorkItem.MAX_GOAL_LENGTH)
        {
            throw new ArgumentException("Use up to 4000 characters.", nameof(answer));
        }
        using var lease = Acquire(snapshot.Name);
        return Change(snapshot.Name, item =>
        {
            if (item.Question is not { } question || question != snapshot.Question || item.Updated != snapshot.Updated
                || item.Requests != snapshot.Requests)
            {
                throw new InvalidOperationException("Refresh the task before answering a pending question.");
            }
            var reply = new WorkReply(item.Results.Length + 1, question, answer.Trim());
            return item with
            {
                State = WorkState.Paused, Replies = item.Replies.Add(reply), PendingDraft = null, Error = null
            };
        });
    }

    /// <inheritdoc/>
    public WorkItem Decide(string name, Guid id, bool approve) => Change(name, item =>
        item is { Active: true, Approval: { Granted: null } request } && request.Id == id
            ? item with { Approval = request with { Granted = approve } }
            : throw new InvalidOperationException("The approval is no longer pending."));

    FileStream IWorkStore.Acquire(string name) => Acquire(name);

    private FileStream Acquire(string name)
    {
        WorkItem.ValidateName(name);
        Directory.CreateDirectory(_root);
        try
        {
            return new FileStream(Path.Combine(_root, $"job-{name}.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException error)
        {
            throw new InvalidOperationException("Another executor holds this task.", error);
        }
    }

    WorkItem IWorkStore.Create(WorkItem item) => Execute(command =>
    {
        command.CommandText = "INSERT OR IGNORE INTO jobs(name,body,updated) VALUES($name,$body,$updated)";
        command.Parameters.AddWithValue("$name", item.Name);
        Bind(command, item);
        return command.ExecuteNonQuery() == 1 ? item : throw new InvalidOperationException("Task already exists.");
    });

    WorkItem IWorkStore.Change(string name, Func<WorkItem, WorkItem> change) => Change(name, change);

    private WorkItem Change(string name, Func<WorkItem, WorkItem> change) => Execute(command =>
    {
        using var transaction = command.Connection!.BeginTransaction();
        command.Transaction = transaction;
        var item = change(Read(command, name)) with { Updated = DateTimeOffset.UtcNow };
        command.CommandText = "UPDATE jobs SET body=$body, updated=$updated WHERE name=$name";
        Bind(command, item);
        command.ExecuteNonQuery();
        transaction.Commit();
        return item;
    });

    private static WorkItem Read(SqliteCommand command, string name)
    {
        WorkItem.ValidateName(name);
        command.CommandText = "SELECT body FROM jobs WHERE name=$name";
        command.Parameters.AddWithValue("$name", name);
        return command.ExecuteScalar() is string json ? Decode(json) : throw new KeyNotFoundException("Task not found.");
    }

    private static WorkItem Decode(string json) =>
        JsonSerializer.Deserialize<WorkItem>(json) ?? throw new InvalidDataException("Invalid saved task.");

    private static void Bind(SqliteCommand command, WorkItem item)
    {
        command.Parameters.AddWithValue("$body", JsonSerializer.Serialize(item));
        command.Parameters.AddWithValue("$updated", item.Updated.UtcTicks);
    }

    private T Execute<T>(Func<SqliteCommand, T> operation)
    {
        Directory.CreateDirectory(_root);
        try
        {
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(_root, "tasks-v1.sqlite"), Pooling = false
            }.ConnectionString);
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS jobs(name TEXT PRIMARY KEY,body TEXT NOT NULL,updated INTEGER NOT NULL)
                """;
            command.ExecuteNonQuery();
            return operation(command);
        }
        catch (SqliteException error)
        {
            throw new IOException("Cannot access the task database.", error);
        }
    }

    private readonly string _root;
}
