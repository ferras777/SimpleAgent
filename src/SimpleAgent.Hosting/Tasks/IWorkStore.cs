using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace SimpleAgent.Hosting;

/// <summary>Serializes state changes in SQLite and excludes duplicate executors across processes.</summary>
public interface IWorkStore
{
    /// <summary>Lists the saved tasks in most recently updated order.</summary>
    IReadOnlyList<WorkItem> List();

    /// <summary>Reads the latest committed task state.</summary>
    /// <param name="name">The local task name.</param>
    WorkItem Get(string name);

    /// <summary>Asks an active executor to stop after the current step.</summary>
    /// <param name="name">The local task name.</param>
    WorkItem Pause(string name);

    /// <summary>Stops a task permanently and rejects subsequent step commits.</summary>
    /// <param name="name">The local task name.</param>
    WorkItem Cancel(string name);

    /// <summary>Replaces pending instructions while retaining the committed prefix.</summary>
    /// <param name="name">The local task name.</param>
    /// <param name="pending">All remaining steps, in their new order.</param>
    WorkItem Edit(string name, IEnumerable<string> pending);

    internal FileStream Acquire(string name);
    internal WorkItem Create(WorkItem item);
    internal WorkItem Change(string name, Func<WorkItem, WorkItem> change);
}
