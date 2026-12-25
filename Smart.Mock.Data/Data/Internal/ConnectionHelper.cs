namespace Smart.Mock.Data.Internal;

using System.Data;
using System.Data.Common;

internal static class ConnectionHelper
{
    public static void EnsureOpen(DbConnection? connection)
    {
        if (connection is not { State: ConnectionState.Open })
        {
            throw new InvalidOperationException("The connection is not open.");
        }
    }

    public static void EnsureExecutable(DbConnection? connection, DbTransaction? transaction)
    {
        EnsureOpen(connection);
        (connection as MockDbConnection)?.EnsureExecutable(transaction);
    }
}
