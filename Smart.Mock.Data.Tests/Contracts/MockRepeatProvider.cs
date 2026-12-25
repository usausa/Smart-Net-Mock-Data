namespace Smart.Mock.Contracts;

using System.Data.Common;

using Smart.Mock.Data;

public sealed class MockRepeatProvider : IContractProvider
{
    public DbConnection CreateConnection() => new MockRepeatDbConnection(null);

    public DbCommand CreateNonQueryCommand(DbConnection? connection) => CreateCommand(connection, static () => 1);

    public DbCommand CreateScalarCommand(DbConnection? connection) => CreateCommand(connection, static () => 1);

    public DbCommand CreateReaderCommand(DbConnection? connection) => CreateCommand(connection, MockReaders.Employees);

    private static MockRepeatDbCommand CreateCommand(DbConnection? connection, Func<object> result) =>
        new(result()) { Connection = connection };
}
