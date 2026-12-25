namespace Smart.Mock.Contracts;

using System.Data;

public abstract class CloseConnectionContractTests(IContractProvider provider)
{
    [Fact]
    public void CloseReaderClosesConnection()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.CloseConnection);

        while (reader.Read())
        {
            Assert.Equal(ConnectionState.Open, con.State);
        }

        Assert.Equal(ConnectionState.Open, con.State);
        reader.Close();
        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public async Task DisposeReaderClosesConnection()
    {
        await using var con = provider.CreateConnection();
        await con.OpenAsync(TestContext.Current.CancellationToken);
        await using var cmd = provider.CreateReaderCommand(con);

        await using (await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection, TestContext.Current.CancellationToken))
        {
            Assert.Equal(ConnectionState.Open, con.State);
        }

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public void ClosedReaderKeepsReopenedConnection()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.CloseConnection);
        reader.Close();
        con.Open();

        reader.Close();

        Assert.Equal(ConnectionState.Open, con.State);
    }

    [Fact]
    public void ConnectionStaysOpenByDefault()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);

        cmd.ExecuteReader().Dispose();

        Assert.Equal(ConnectionState.Open, con.State);
    }
}

public sealed class SqliteCloseConnectionContractTests() : CloseConnectionContractTests(new SqliteProvider());

public sealed class MockCloseConnectionContractTests() : CloseConnectionContractTests(new MockProvider());

public sealed class MockRepeatCloseConnectionContractTests() : CloseConnectionContractTests(new MockRepeatProvider());
