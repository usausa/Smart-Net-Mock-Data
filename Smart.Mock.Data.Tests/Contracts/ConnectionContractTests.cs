namespace Smart.Mock.Contracts;

using System.Data;

public abstract class ConnectionContractTests(IContractProvider provider)
{
    [Fact]
    public void DisposeClosesConnection()
    {
        var con = provider.CreateConnection();
        con.Open();
        Assert.Equal(ConnectionState.Open, con.State);

        con.Dispose();

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public async Task DisposeAsyncClosesConnection()
    {
        var con = provider.CreateConnection();
        await con.OpenAsync(TestContext.Current.CancellationToken);
        Assert.Equal(ConnectionState.Open, con.State);

        await con.DisposeAsync();

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public void CloseCanBeRepeated()
    {
        using var con = provider.CreateConnection();
        con.Close();
        con.Open();

        con.Close();
        con.Close();

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public void ClosedConnectionCanBeReopened()
    {
        using var con = provider.CreateConnection();
        con.Open();
        con.Close();

        con.Open();

        Assert.Equal(ConnectionState.Open, con.State);
    }

    [Fact]
    public void ExecuteAfterCloseThrows()
    {
        using var con = provider.CreateConnection();
        using var cmd = provider.CreateNonQueryCommand(con);
        con.Open();
        con.Close();

        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
    }

    [Fact]
    public void BeginTransactionOnClosedConnectionThrows()
    {
        using var con = provider.CreateConnection();

        Assert.Throws<InvalidOperationException>(con.BeginTransaction);
    }
}

public sealed class SqliteConnectionContractTests() : ConnectionContractTests(new SqliteProvider());

public sealed class MockConnectionContractTests() : ConnectionContractTests(new MockProvider());

public sealed class MockRepeatConnectionContractTests() : ConnectionContractTests(new MockRepeatProvider());
