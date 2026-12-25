namespace Smart.Mock;

using Smart.Mock.Data;

public sealed class TransactionTests
{
    [Fact]
    public void CloseRollsBackActiveTransaction()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var tx = (MockDbTransaction)con.BeginTransaction();
        using var repeatCon = new MockRepeatDbConnection(1);
        repeatCon.Open();
        using var repeatTx = (MockDbTransaction)repeatCon.BeginTransaction();

        con.Close();
        repeatCon.Close();

        Assert.Equal(TransactionStatus.RollBacked, tx.TransactionStatus);
        Assert.Equal(TransactionStatus.RollBacked, repeatTx.TransactionStatus);
    }

    [Fact]
    public void CommittedStatusIsKeptAfterDispose()
    {
        using var con = new MockDbConnection();
        con.Open();
        using (var tx = con.BeginTransaction())
        {
            tx.Commit();
        }

        con.Close();

        Assert.Equal(TransactionStatus.Committed, con.Transactions[0].TransactionStatus);
    }

    [Fact]
    public void ConnectionIsClearedAfterDispose()
    {
        using var con = new MockDbConnection();
        con.Open();
        var tx = con.BeginTransaction();

        tx.Dispose();

        Assert.Null(tx.Connection);
        Assert.Equal(TransactionStatus.RollBacked, con.Transactions[0].TransactionStatus);
    }
}
