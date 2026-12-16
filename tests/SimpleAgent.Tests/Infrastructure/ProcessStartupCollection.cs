using Xunit;

namespace SimpleAgent.Tests;

// Keep deadline-sensitive browser and MCP startup away from other test collections under coverage.
[CollectionDefinition(nameof(ProcessStartupCollection), DisableParallelization = true)]
public sealed class ProcessStartupCollection;
