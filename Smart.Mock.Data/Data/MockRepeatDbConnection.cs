namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Smart.Mock.Data.Internal;

#pragma warning disable IDE0032
public sealed class MockRepeatDbConnection : DbConnection
{
    private readonly object? result;

    private string database = string.Empty;

    private ConnectionState state;

    private MockDbTransaction? transaction;

    [AllowNull]
    public override string ConnectionString { get => field ?? string.Empty; set; }

    public override string Database => database;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => state;

    public MockRepeatDbConnection(object? result)
    {
        this.result = result;
    }

    public override void Open()
    {
        if (state == ConnectionState.Open)
        {
            throw new InvalidOperationException("The connection is already open.");
        }

        state = ConnectionState.Open;
    }

    public override void Close()
    {
        transaction?.Dispose();
        state = ConnectionState.Closed;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Close();
        }

        base.Dispose(disposing);
    }

    public override void ChangeDatabase(string databaseName)
    {
        database = databaseName;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        ConnectionHelper.EnsureOpen(this);
        if (transaction is { TransactionStatus: TransactionStatus.Unknown })
        {
            throw new InvalidOperationException("The connection is already in a transaction.");
        }

        transaction = new MockDbTransaction(this, isolationLevel);
        return transaction;
    }

    protected override DbCommand CreateDbCommand()
    {
        var command = new MockRepeatDbCommand(result)
        {
            Connection = this
        };
        return command;
    }
}
#pragma warning restore IDE0032
