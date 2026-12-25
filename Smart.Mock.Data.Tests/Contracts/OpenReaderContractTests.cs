namespace Smart.Mock.Contracts;

using System.Data;

public abstract class OpenReaderContractTests(IContractProvider provider)
{
    [Fact]
    public void ExecuteWithOpenReaderThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var nonQuery = provider.CreateNonQueryCommand(con);
        using var scalar = provider.CreateScalarCommand(con);
        using var other = provider.CreateReaderCommand(con);
        using (var reader = cmd.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(() => nonQuery.ExecuteNonQuery());
            while (reader.Read())
            {
                Assert.Throws<InvalidOperationException>(scalar.ExecuteScalar);
            }

            Assert.Throws<InvalidOperationException>(other.ExecuteReader);
        }

        Assert.NotNull(scalar.ExecuteScalar());
    }

    [Fact]
    public void BeginTransactionWithOpenReaderThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using (cmd.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(con.BeginTransaction);
        }

        using var tx = con.BeginTransaction();
        Assert.Same(con, tx.Connection);
    }

    [Fact]
    public void CompleteTransactionWithOpenReaderThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var tx = con.BeginTransaction();
        using var cmd = provider.CreateReaderCommand(con);
        cmd.Transaction = tx;
        using (cmd.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(tx.Commit);
            Assert.Throws<InvalidOperationException>(tx.Rollback);
            Assert.Throws<InvalidOperationException>(tx.Dispose);
            Assert.Same(con, tx.Connection);
        }

        tx.Commit();
        Assert.Null(tx.Connection);
    }

    [Fact]
    public void CompletedTransactionIsDisposedWithOpenReader()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        var tx = con.BeginTransaction();
        tx.Commit();
        using var reader = cmd.ExecuteReader();

        tx.Dispose();

        Assert.True(reader.Read());
    }

    [Fact]
    public void CompletedTransactionOfCommandIsIgnored()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateScalarCommand(con);
        using var completed = con.BeginTransaction();
        completed.Commit();
        cmd.Transaction = completed;

        Assert.NotNull(cmd.ExecuteScalar());

        cmd.Transaction = completed;
        using var tx = con.BeginTransaction();
        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
    }

    [Fact]
    public void StateChangeIsRaisedOnceWithCloseConnection()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        var first = cmd.ExecuteReader(CommandBehavior.CloseConnection);
        var changes = new List<(ConnectionState State, bool ReaderClosed)>();
        con.StateChange += (_, e) => changes.Add((e.CurrentState, first.IsClosed));

        con.Close();
        con.Open();
        cmd.ExecuteReader(CommandBehavior.CloseConnection).Close();

        Assert.Equal([(ConnectionState.Closed, true), (ConnectionState.Open, true), (ConnectionState.Closed, true)], changes);
    }
}

public sealed class MockOpenReaderContractTests() : OpenReaderContractTests(new MockProvider());
