namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;

public sealed class MockDbTransaction : DbTransaction
{
    private readonly DbConnection connection;

    public TransactionStatus TransactionStatus { get; private set; } = TransactionStatus.Unknown;

    protected override DbConnection? DbConnection => TransactionStatus == TransactionStatus.Unknown ? connection : null;

    public override IsolationLevel IsolationLevel { get; }

    public MockDbTransaction(DbConnection connection, IsolationLevel isolationLevel)
    {
        this.connection = connection;
        IsolationLevel = isolationLevel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (TransactionStatus == TransactionStatus.Unknown)
            {
                EnsureNoReader();
                TransactionStatus = TransactionStatus.RollBacked;
            }
        }

        base.Dispose(disposing);
    }

    public override void Commit() => Complete(TransactionStatus.Committed);

    public override void Rollback() => Complete(TransactionStatus.RollBacked);

    private void Complete(TransactionStatus status)
    {
        if (TransactionStatus != TransactionStatus.Unknown)
        {
            throw new InvalidOperationException("The transaction has completed.");
        }

        EnsureNoReader();
        TransactionStatus = status;
    }

    private void EnsureNoReader() => (connection as MockDbConnection)?.EnsureNoReader();
}
