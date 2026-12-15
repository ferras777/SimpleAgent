using SimpleAgent.Models.Tools;
using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Logic")]
public sealed class NativeFunctionTests
{
    [Theory]
    [InlineData(ToolNames.CALCULATOR, "operation", "divide")]
    [InlineData(ToolNames.UNIT_CONVERT, "to", "km")]
    public void SchemaUsesRequiredParametersAndDomainValues(string name, string parameter, string value)
    {
        var tool = NativeFunctions.Get(name);
        var schema = tool.JsonSchema;
        Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
        var fields = schema.GetProperty("properties");
        Assert.Equal(fields.EnumerateObject().Select(field => field.Name),
            schema.GetProperty("required").EnumerateArray().Select(field => field.GetString()));
        Assert.Contains(value, fields.GetProperty(parameter).GetProperty("enum").EnumerateArray()
            .Select(item => item.GetString()));
    }
}
