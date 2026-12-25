namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;

public abstract class ConnectionUseContractTests(IContractProvider provider)
{
    [Fact]
    public void StateChangeIsRaised()
    {
        var con = provider.CreateConnection();
        var changes = new List<(object? Sender, ConnectionState Original, ConnectionState Current, ConnectionState State)>();
        con.StateChange += (sender, e) => changes.Add((sender, e.OriginalState, e.CurrentState, ((DbConnection)sender).State));

        con.Close();
        con.Open();
        con.Close();
        con.Close();
        con.Open();
        con.Dispose();

        Assert.Equal(
            [
                (con, ConnectionState.Closed, ConnectionState.Open, ConnectionState.Open),
                (con, ConnectionState.Open, ConnectionState.Closed, ConnectionState.Closed),
                (con, ConnectionState.Closed, ConnectionState.Open, ConnectionState.Open),
                (con, ConnectionState.Open, ConnectionState.Closed, ConnectionState.Closed)
            ],
            changes);
    }

    [Fact]
    public void CloseFinishesReaderAndTransactionBeforeStateChange()
    {
        using var con = provider.CreateConnection();
        con.Open();
        var tx = con.BeginTransaction();
        using var cmd = provider.CreateReaderCommand(con);
        cmd.Transaction = tx;
        var reader = cmd.ExecuteReader();
        var changes = new List<(bool ReaderClosed, bool TransactionCompleted)>();
        con.StateChange += (_, _) => changes.Add((reader.IsClosed, tx.Connection is null));

        con.Close();

        Assert.Equal([(true, true)], changes);
    }

    [Fact]
    public void ReaderIsClosedWithConnection()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        Assert.True(reader.Read());

        con.Close();
        con.Open();

        Assert.True(reader.IsClosed);
        Assert.Throws<InvalidOperationException>(() => reader.Read());
    }

    [Fact]
    public void ExecuteWithOpenReaderOfCommandThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using (var reader = cmd.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(cmd.ExecuteReader);
            Assert.True(reader.Read());
        }

        using var next = cmd.ExecuteReader();
        Assert.True(next.Read());
    }

    [Fact]
    public void ExecuteWithoutTransactionOfConnectionThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateScalarCommand(con);
        using var tx = con.BeginTransaction();

        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);

        cmd.Transaction = tx;
        Assert.NotNull(cmd.ExecuteScalar());
    }

    [Fact]
    public void ExecuteWithTransactionOfOtherConnectionThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var other = provider.CreateConnection();
        other.Open();
        using var otherTx = other.BeginTransaction();
        using var cmd = provider.CreateScalarCommand(con);
        cmd.Transaction = otherTx;

        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);

        using var tx = con.BeginTransaction();
        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
    }
}

public sealed class SqliteConnectionUseContractTests() : ConnectionUseContractTests(new SqliteProvider());

public sealed class MockConnectionUseContractTests() : ConnectionUseContractTests(new MockProvider());
