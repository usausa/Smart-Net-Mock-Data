namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Smart.Mock.Data.Internal;

#pragma warning disable IDE0032
public sealed class MockDbConnection : DbConnection
{
    private static readonly StateChangeEventArgs OpenedEventArgs = new(ConnectionState.Closed, ConnectionState.Open);

    private static readonly StateChangeEventArgs ClosedEventArgs = new(ConnectionState.Open, ConnectionState.Closed);

    private readonly Queue<MockDbCommand> setupedCommands = new();
    private readonly List<MockDbCommand> commands = [];
    private readonly List<MockDbTransaction> transactions = [];

    private string database = string.Empty;

    private ConnectionState state;

    private MockDbTransaction? transaction;

    private MockDataReader? reader;

    private Queue<MockDbBatch>? setupedBatches;

    public IList<MockDbCommand> Commands => commands;

    public IList<MockDbBatch> Batches => field ??= [];

    public IList<MockDbTransaction> Transactions => transactions;

    [AllowNull]
    public override string ConnectionString { get => field ?? string.Empty; set; }

    public override string Database => database;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => state;

    public override void Open()
    {
        if (state == ConnectionState.Open)
        {
            throw new InvalidOperationException("The connection is already open.");
        }

        state = ConnectionState.Open;
        OnStateChange(OpenedEventArgs);
    }

    public override void Close()
    {
        if (state == ConnectionState.Closed)
        {
            return;
        }

        state = ConnectionState.Closed;
        if (HasOpenReader)
        {
            reader.Close();
        }

        transaction?.Dispose();
        OnStateChange(ClosedEventArgs);
    }

    [MemberNotNullWhen(true, nameof(reader))]
    private bool HasOpenReader => (reader is not null) && reader.IsOpenOn(this);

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
        EnsureNoReader();
        if (transaction is { TransactionStatus: TransactionStatus.Unknown })
        {
            throw new InvalidOperationException("The connection is already in a transaction.");
        }

        transaction = new MockDbTransaction(this, isolationLevel);
        transactions.Add(transaction);
        return transaction;
    }

    internal void EnsureNoReader()
    {
        if (HasOpenReader)
        {
            throw new InvalidOperationException("The connection already has an open reader.");
        }
    }

    internal void EnsureExecutable(DbTransaction? commandTransaction)
    {
        EnsureNoReader();
        var owner = commandTransaction?.Connection;
        if ((owner != this) && ((owner is not null) || (transaction?.Connection is not null)))
        {
            throw new InvalidOperationException("The transaction of the command does not match the transaction of the connection.");
        }
    }

    internal void SetReader(MockDataReader value) => reader = value;

    protected override DbCommand CreateDbCommand()
    {
        var command = setupedCommands.Count > 0 ? setupedCommands.Dequeue() : new MockDbCommand();
        command.Connection = this;
        commands.Add(command);
        return command;
    }

    public override bool CanCreateBatch => true;

    protected override DbBatch CreateDbBatch()
    {
        var batch = setupedBatches is { Count: > 0 } ? setupedBatches.Dequeue() : new MockDbBatch();
        batch.Connection = this;
        Batches.Add(batch);
        return batch;
    }

    public void SetupCommand(MockDbCommand command)
    {
        setupedCommands.Enqueue(command);
    }

    public void SetupCommand(Action<MockDbCommand> action)
    {
#pragma warning disable CA2000
        var command = new MockDbCommand();
#pragma warning restore CA2000
        action(command);
        setupedCommands.Enqueue(command);
    }

    public void SetupBatch(MockDbBatch batch)
    {
        setupedBatches ??= new();
        setupedBatches.Enqueue(batch);
    }

    public void SetupBatch(Action<MockDbBatch> action)
    {
#pragma warning disable CA2000
        var batch = new MockDbBatch();
#pragma warning restore CA2000
        action(batch);
        SetupBatch(batch);
    }
}
#pragma warning restore IDE0032
