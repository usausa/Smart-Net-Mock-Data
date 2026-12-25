namespace Smart.Mock;

using Smart.Mock.Data;

public sealed class SetupResultTests
{
    [Theory]
    [InlineData(null, "null")]
    [InlineData(1L, "System.Int64")]
    public void ExecuteNonQueryWithInvalidResultThrows(object? result, string type)
    {
        using var con = new MockDbConnection();
        con.SetupCommand(cmd => cmd.SetupResult(result));
        con.SetupBatch(batch => batch.SetupResult(result));
        con.Open();
        using var repeat = new MockRepeatDbConnection(result);
        repeat.Open();
        using var cmd = con.CreateCommand();
        using var batch = con.CreateBatch();
        using var repeatCmd = repeat.CreateCommand();

        var message = $"The setup result must be 'System.Int32', but was '{type}'.";
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery()).Message);
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery()).Message);
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(() => repeatCmd.ExecuteNonQuery()).Message);
    }

    [Theory]
    [InlineData(null, "null")]
    [InlineData(1, "System.Int32")]
    public void ExecuteReaderWithInvalidResultThrows(object? result, string type)
    {
        using var con = new MockDbConnection();
        con.SetupCommand(cmd => cmd.SetupResult(result));
        con.SetupBatch(batch => batch.SetupResult(result));
        con.Open();
        using var repeat = new MockRepeatDbConnection(result);
        repeat.Open();
        using var cmd = con.CreateCommand();
        using var batch = con.CreateBatch();
        using var repeatCmd = repeat.CreateCommand();

        var message = $"The setup result must be 'System.Data.Common.DbDataReader', but was '{type}'.";
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(cmd.ExecuteReader).Message);
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader()).Message);
        Assert.Equal(message, Assert.Throws<InvalidOperationException>(repeatCmd.ExecuteReader).Message);
    }
}
