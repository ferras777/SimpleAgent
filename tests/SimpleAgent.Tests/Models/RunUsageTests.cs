using SimpleAgent.Models.Runs;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Models")]
public sealed class RunUsageTests
{
    [Fact]
    public void MissingUsageRemainsUnknownWhenMoreTurnsComplete()
    {
        var usage = new RunUsage();
        usage.Include(7);
        usage.Include(null);
        usage.Include(5);
        Assert.Equal(3, usage.Turns);
        Assert.Null(usage.Tokens);
    }

    [Fact]
    public void InvalidUsageCannotAdvanceTheRun()
    {
        var usage = new RunUsage();
        usage.Include(int.MaxValue);
        usage.Include(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => usage.Include(-1));
        Assert.Equal(2, usage.Turns);
        Assert.Equal(1L + int.MaxValue, usage.Tokens);
    }
}
