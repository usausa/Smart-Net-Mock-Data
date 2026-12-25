namespace Smart.Mock.Contracts;

using System.Data.Common;

using Smart.Mock.Data;

public sealed class MockProvider : IContractProvider
{
    public DbConnection CreateConnection() => new MockDbConnection();

    public DbCommand CreateNonQueryCommand(DbConnection? connection) => CreateCommand(connection, static () => 1);

    public DbCommand CreateScalarCommand(DbConnection? connection) => CreateCommand(connection, static () => 1);

    public DbCommand CreateReaderCommand(DbConnection? connection) => CreateCommand(connection, MockReaders.Employees);

    private static MockDbCommand CreateCommand(DbConnection? connection, Func<object> result)
    {
        var command = new MockDbCommand { Connection = connection };
        command.SetupResult(result());
        command.SetupResult(result());
        return command;
    }
}
