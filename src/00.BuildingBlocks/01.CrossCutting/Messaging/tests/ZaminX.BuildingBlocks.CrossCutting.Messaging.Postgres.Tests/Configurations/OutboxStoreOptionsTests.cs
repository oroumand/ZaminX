using ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Configurations;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Postgres.Tests.Configurations;

public class OutboxStoreOptionsTests
{
    [Fact]
    public void Schema_Should_Default_To_Messaging()
    {
        Assert.Equal("messaging", new OutboxStoreOptions().Schema);
    }

    [Theory]
    [InlineData("public")]
    [InlineData("my_schema")]
    [InlineData("_internal")]
    [InlineData("Schema1")]
    public void Schema_Should_Accept_Simple_Identifiers(string schema)
    {
        var options = new OutboxStoreOptions { Schema = schema };

        Assert.Equal(schema, options.Schema);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("has space")]
    [InlineData("1leadingDigit")]
    [InlineData("with-dash")]
    [InlineData("with.dot")]
    [InlineData("drop;table")]
    public void Schema_Should_Reject_Values_That_Are_Not_Simple_Identifiers(string schema)
    {
        Assert.Throws<ArgumentException>(() => new OutboxStoreOptions { Schema = schema });
    }
}
