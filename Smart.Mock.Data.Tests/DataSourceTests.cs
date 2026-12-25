namespace Smart.Mock;

using System.Data;

using Smart.Mock.Contracts;
using Smart.Mock.Data;

#pragma warning disable xUnit1051
public sealed class DataSourceTests
{
    [Fact]
    public void OpenConnectionReturnsSetupConnection()
    {
        using var dataSource = new MockDbDataSource("Server=mock");
        dataSource.SetupConnection(static con => con.SetupCommand(static cmd => cmd.SetupResult(1)));

        using var con = dataSource.OpenConnection();

        Assert.NotNull(con);
    }

    [Fact]
    public void ConnectionsHistoryIsRecorded()
    {
        using var dataSource = new MockDbDataSource("Server=mock");
        dataSource.SetupConnection(static con => con.SetupCommand(static cmd => cmd.SetupResult(1)));

        using var con = dataSource.OpenConnection();

        Assert.Single(dataSource.Connections);
    }

    [Fact]
    public void ConnectionStringIsAssignedToConnection()
    {
        using var dataSource = new MockDbDataSource("Server=mock");
        using var mockCon = new MockDbConnection();
        dataSource.SetupConnection(mockCon);

        using var con = dataSource.OpenConnection();

        Assert.Equal("Server=mock", con.ConnectionString);
    }

    [Fact]
    public async Task OpenConnectionAsyncReturnsSetupConnection()
    {
        await using var dataSource = new MockDbDataSource("Server=mock");
        dataSource.SetupConnection(static con => con.SetupCommand(static cmd => cmd.SetupResult(1)));

        await using var con = await dataSource.OpenConnectionAsync();

        Assert.NotNull(con);
    }

    [Fact]
    public void CreateConnectionReturnsNewMockConnection()
    {
        using var dataSource = new MockDbDataSource("Server=mock");

        using var con = dataSource.CreateConnection();

        Assert.IsType<MockDbConnection>(con);
    }

    [Fact]
    public void ConnectionsAreCreatedInParallel()
    {
        const int count = 20000;
        using var dataSource = new MockDbDataSource();

        CreateConnectionsInParallel(dataSource, count);

        Assert.Equal(count, dataSource.Connections.Distinct().Count());
        Assert.All(dataSource.Connections, static con => Assert.Equal("Setup", con.Database));
    }

    private static void CreateConnectionsInParallel(MockDbDataSource dataSource, int count)
    {
        Parallel.For(0, count, _ => dataSource.SetupConnection(static con => con.ChangeDatabase("Setup")));
        Parallel.For(0, count, _ => dataSource.CreateConnection());
    }

    [Fact]
    public void BatchIsExecutedOnSetupConnection()
    {
        using var dataSource = new MockDbDataSource();
        dataSource.SetupConnection(static con => con.SetupBatch(static batch => batch.SetupResult(2)));

        using var batch = dataSource.CreateBatch();
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE Data SET Id = 1" });
        var result = batch.ExecuteNonQuery();

        Assert.Equal(2, result);
        var con = Assert.Single(dataSource.Connections);
        Assert.Equal(ConnectionState.Closed, con.State);
        var executed = Assert.Single(Assert.Single(con.Batches).ExecutedBatchCommands);
        Assert.Equal("UPDATE Data SET Id = 1", executed.CommandText);
    }

    [Fact]
    public void ReaderOfBatchClosesConnection()
    {
        using var result = MockReaders.Employees();
        using var prepared = new MockDbBatch();
        prepared.SetupResult(result);
        using var con = new MockDbConnection();
        con.SetupBatch(prepared);
        using var dataSource = new MockDbDataSource();
        dataSource.SetupConnection(con);
        using var batch = dataSource.CreateBatch();

        using (var reader = batch.ExecuteReader())
        {
            Assert.True(reader.Read());
            Assert.Equal(ConnectionState.Open, con.State);
        }

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public void RepeatDataSourceCreatesRepeatConnection()
    {
        using var dataSource = new MockRepeatDbDataSource(42);

        using var con = dataSource.CreateConnection();

        Assert.IsType<MockRepeatDbConnection>(con);
    }
}
