using SimpleAgent.Abstractions;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Entities;
using SimpleAgent.Models.Tools;
using Xunit;

namespace SimpleAgent.Tests;

internal sealed class PathReader : IEntityReader
{
    internal PathReader() : this("Q2", "Q3") { }

    internal PathReader(params string[] children) => _children = children;

    public Task<EntityLookupResult> SearchAsync(string query, CancellationToken token)
    {
        Reads.Add("search");
        return Task.FromResult(EntityLookupResult.Candidates([Item("Q1")]));
    }

    public Task<EntityLookupResult> FollowAsync(EntityId id, EntityProperty property, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Reads.Add($"{id.Value}:{property.Name}");
        if (id.Value == FailingId)
        {
            throw new HttpRequestException("Service unavailable");
        }

        (EntityItem Item, string? Year)[] targets = id.Value switch
        {
            "Q1" when property.Name == "child" => [.. _children.Select(id => (Item(id), (string?)null))],
            "Q2" => [(new EntityItem(new("Q4"), "Prize", ""), "1935")],
            _ => []
        };
        return Task.FromResult(EntityLookupResult.Relations(Item(id.Value), property, targets, targets.Length));
    }

    private static EntityItem Item(string id) => new(new(id), id, "");

    internal string? FailingId { get; init; }
    internal List<string> Reads { get; } = [];
    private readonly string[] _children;
}
