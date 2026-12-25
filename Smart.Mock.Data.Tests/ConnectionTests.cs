namespace Smart.Mock;

using System.Data;

using Smart.Mock.Contracts;
using Smart.Mock.Data;

public sealed class ConnectionTests
{
    [Fact]
    public void ConnectionStringIsEmptyByDefault()
    {
        using var con = new MockDbConnection();
        using var repeatCon = new MockRepeatDbConnection(1);

        Assert.Equal(string.Empty, con.ConnectionString);
        Assert.Equal(string.Empty, repeatCon.ConnectionString);
    }

    [Fact]
    public void ThrowsWhenConnectionIsAlreadyOpen()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var repeatCon = new MockRepeatDbConnection(1);
        repeatCon.Open();

        Assert.Throws<InvalidOperationException>(con.Open);
        Assert.Throws<InvalidOperationException>(repeatCon.Open);
    }

    [Fact]
    public void ExecuteOnClosedConnectionIsNotRecorded()
    {
        using var con = new MockDbConnection();
        con.SetupCommand(static cmd => cmd.SetupResult(1));
        using var cmd = con.CreateCommand();

        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
        Assert.Empty(con.Commands[0].ExecutedCommands);

        con.Open();

        Assert.Equal(1, cmd.ExecuteNonQuery());
        Assert.Single(con.Commands[0].ExecutedCommands);
    }

    [Fact]
    public void ExecuteOnBusyConnectionIsNotRecorded()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var result = MockReaders.Employees();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(result);
        cmd.SetupResult(1);

        using (cmd.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
        }

        Assert.Single(cmd.ExecutedCommands);
        Assert.Equal(1, cmd.ExecuteNonQuery());
        Assert.Equal(2, cmd.ExecutedCommands.Count);
    }

    [Fact]
    public void ResetReaderCanBeUsedAgain()
    {
        using var result = MockReaders.Employees();
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        using var otherCon = new MockDbConnection();
        otherCon.Open();
        using var otherCmd = new MockDbCommand();
        otherCmd.Connection = otherCon;

        cmd.SetupResult(result);
        cmd.ExecuteReader().Close();
        result.Reset();
        cmd.SetupResult(result);
        cmd.ExecuteReader().Close();
        result.Reset();
        otherCmd.SetupResult(result);
        using var reader = otherCmd.ExecuteReader();

        cmd.SetupResult(1);
        Assert.Equal(1, cmd.ExecuteNonQuery());
        con.Close();
        Assert.True(reader.Read());
        otherCmd.SetupResult(1);
        Assert.Throws<InvalidOperationException>(() => otherCmd.ExecuteNonQuery());
    }

    [Fact]
    public void ReaderOfOtherTypeIsNotTracked()
    {
        using var table = new DataTable();
        using var reader = table.CreateDataReader();
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(reader);
        cmd.SetupResult(1);

        cmd.ExecuteReader();

        Assert.Equal(1, cmd.ExecuteNonQuery());
        con.Close();
        Assert.False(reader.IsClosed);
    }

    [Fact]
    public void DisposedConnectionCanBeReopened()
    {
        using var con = new MockDbConnection();
        con.SetupCommand(static cmd => cmd.SetupResult(1));
        using (con)
        {
            con.Open();
        }

        con.Open();
        using var cmd = con.CreateCommand();

        Assert.Equal(ConnectionState.Open, con.State);
        Assert.Equal(1, cmd.ExecuteNonQuery());
    }
}
