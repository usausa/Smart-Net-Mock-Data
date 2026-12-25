namespace Smart.Mock.Data;

using System.Data.Common;

#pragma warning disable IDE0032
public sealed class MockDbDataSource : DbDataSource
{
    private readonly Lock sync = new();

    private readonly Queue<MockDbConnection> setupedConnections = new();

    private readonly List<MockDbConnection> connections = [];

    public override string ConnectionString { get; }

    public IList<MockDbConnection> Connections => connections;

    public MockDbDataSource(string connectionString = "")
    {
        ConnectionString = connectionString;
    }

    protected override DbConnection CreateDbConnection()
    {
        lock (sync)
        {
            var connection = setupedConnections.Count > 0 ? setupedConnections.Dequeue() : new MockDbConnection();
            connection.ConnectionString = ConnectionString;
            connections.Add(connection);
            return connection;
        }
    }

    public void SetupConnection(MockDbConnection connection)
    {
        lock (sync)
        {
            setupedConnections.Enqueue(connection);
        }
    }

    public void SetupConnection(Action<MockDbConnection> action)
    {
#pragma warning disable CA2000
        var connection = new MockDbConnection();
#pragma warning restore CA2000
        action(connection);
        SetupConnection(connection);
    }
}
#pragma warning restore IDE0032
