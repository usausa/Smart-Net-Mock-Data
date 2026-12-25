namespace Smart.Mock.Contracts;

using System.Data;

public abstract class DefaultValueContractTests(IContractProvider provider)
{
    [Fact]
    public void CommandHasDefaultValues()
    {
        using var con = provider.CreateConnection();
        using var cmd = con.CreateCommand();

        Assert.Equal(CommandType.Text, cmd.CommandType);
        Assert.Equal(30, cmd.CommandTimeout);
        Assert.Equal(string.Empty, cmd.CommandText);
    }

    [Fact]
    public void NullTextIsEmpty()
    {
        using var con = provider.CreateConnection();
        using var cmd = provider.CreateNonQueryCommand(con);

        cmd.CommandText = null;
        con.ConnectionString = null;

        Assert.Equal(string.Empty, cmd.CommandText);
        Assert.Equal(string.Empty, con.ConnectionString);
    }
}

public sealed class SqliteDefaultValueContractTests() : DefaultValueContractTests(new SqliteProvider());

public sealed class SqlClientDefaultValueContractTests() : DefaultValueContractTests(new SqlClientProvider());

public sealed class MockDefaultValueContractTests() : DefaultValueContractTests(new MockProvider());

public sealed class MockRepeatDefaultValueContractTests() : DefaultValueContractTests(new MockRepeatProvider());
