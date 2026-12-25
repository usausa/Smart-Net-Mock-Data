namespace Smart.Mock.Contracts;

public abstract class TransactionContractTests(IContractProvider provider)
{
    [Fact]
    public void CompleteAfterCommitThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var tx = con.BeginTransaction();
        tx.Commit();

        Assert.Throws<InvalidOperationException>(tx.Commit);
        Assert.Throws<InvalidOperationException>(tx.Rollback);
    }

    [Fact]
    public void CompleteAfterRollbackThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var tx = con.BeginTransaction();
        tx.Rollback();

        Assert.Throws<InvalidOperationException>(tx.Commit);
        Assert.Throws<InvalidOperationException>(tx.Rollback);
    }

    [Fact]
    public void CommitAfterDisposeThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        var tx = con.BeginTransaction();
        tx.Dispose();

        Assert.Throws<InvalidOperationException>(tx.Commit);
    }

    [Fact]
    public void CompleteAfterConnectionCloseThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var tx = con.BeginTransaction();
        con.Close();

        Assert.Throws<InvalidOperationException>(tx.Commit);
        Assert.Throws<InvalidOperationException>(tx.Rollback);
    }

    [Fact]
    public void BeginTransactionInTransactionThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var tx = con.BeginTransaction();

        Assert.Throws<InvalidOperationException>(con.BeginTransaction);
    }

    [Fact]
    public void BeginTransactionAfterCompletion()
    {
        using var con = provider.CreateConnection();
        con.Open();

        con.BeginTransaction().Commit();
        con.BeginTransaction().Rollback();
        con.BeginTransaction().Dispose();
        con.BeginTransaction().Commit();
    }

    [Fact]
    public void ConnectionIsClearedAfterCompletion()
    {
        using var con = provider.CreateConnection();
        con.Open();

        using var tx1 = con.BeginTransaction();
        Assert.Same(con, tx1.Connection);
        tx1.Commit();
        Assert.Null(tx1.Connection);

        using var tx2 = con.BeginTransaction();
        tx2.Rollback();
        Assert.Null(tx2.Connection);
    }
}

public sealed class SqliteTransactionContractTests() : TransactionContractTests(new SqliteProvider());

public sealed class MockTransactionContractTests() : TransactionContractTests(new MockProvider());

public sealed class MockRepeatTransactionContractTests() : TransactionContractTests(new MockRepeatProvider());
