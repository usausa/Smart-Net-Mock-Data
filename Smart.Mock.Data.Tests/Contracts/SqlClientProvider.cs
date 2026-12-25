namespace Smart.Mock.Contracts;

using System.Data.Common;

using Microsoft.Data.SqlClient;

public sealed class SqlClientProvider : IContractProvider
{
    public DbConnection CreateConnection() => new SqlConnection("Data Source=localhost");

    public DbCommand CreateNonQueryCommand(DbConnection? connection) =>
        new SqlCommand("SELECT 1", (SqlConnection?)connection);

    public DbCommand CreateScalarCommand(DbConnection? connection) =>
        new SqlCommand("SELECT 1", (SqlConnection?)connection);

    public DbCommand CreateReaderCommand(DbConnection? connection) =>
        new SqlCommand("SELECT 1", (SqlConnection?)connection);
}
