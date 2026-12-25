namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;

using Microsoft.Data.Sqlite;

public sealed class SqliteProvider : IContractProvider
{
    public DbConnection CreateConnection() => new SqliteConnection("Data Source=:memory:");

    public DbCommand CreateNonQueryCommand(DbConnection? connection) =>
        new SqliteCommand("CREATE TABLE Data (Id INTEGER)", (SqliteConnection?)connection);

    public DbCommand CreateScalarCommand(DbConnection? connection) =>
        new SqliteCommand("SELECT 1", (SqliteConnection?)connection);

    public DbCommand CreateReaderCommand(DbConnection? connection)
    {
        if (connection is { State: ConnectionState.Open })
        {
            using var command = connection.CreateCommand();
            command.CommandText =
                """
                CREATE TABLE IF NOT EXISTS Employee AS
                SELECT 1 AS Id, 'Employee1' AS Name, x'01020304' AS Image, 'EMPLOYEE1' AS Code UNION ALL SELECT 2, NULL, NULL, 'EMPLOYEE2'
                """;
            command.ExecuteNonQuery();
        }

        return new SqliteCommand(
            "SELECT Id, Name, Image, Code AS NAME FROM Employee ORDER BY Id; SELECT COUNT(*) AS Total, MIN(Id) AS Id FROM Employee",
            (SqliteConnection?)connection);
    }
}
