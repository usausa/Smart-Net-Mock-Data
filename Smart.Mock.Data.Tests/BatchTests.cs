namespace Smart.Mock;

using System.Data;

using Smart.Mock.Contracts;
using Smart.Mock.Data;

#pragma warning disable xUnit1051
public sealed class BatchTests
{
    [Fact]
    public void BatchHasDefaultValues()
    {
        using var con = new MockDbConnection();
        using var batch = con.CreateBatch();
        var command = (MockDbBatchCommand)batch.CreateBatchCommand();

        Assert.Equal(30, batch.Timeout);
        Assert.Equal(CommandType.Text, command.CommandType);
        Assert.Equal(string.Empty, command.CommandText);

        command.CommandText = null;
        Assert.Equal(string.Empty, command.CommandText);
    }

    [Fact]
    public void BatchWithOpenReaderOrWithoutTransactionThrows()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "SELECT 1" });
        using var result = MockReaders.Employees();
        batch.SetupResult(result);
        batch.SetupResult(1);
        using (batch.ExecuteReader())
        {
            Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        }

        using var tx = con.BeginTransaction();
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        Assert.Single(batch.ExecutedBatchCommands);

        batch.Transaction = tx;
        Assert.Equal(1, batch.ExecuteNonQuery());
    }

    [Fact]
    public void ExecuteNonQueryReturnSetupResult()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE B SET Y = 2" });

        batch.SetupResult(2);

        var total = batch.ExecuteNonQuery();

        Assert.Equal(2, total);
    }

    [Fact]
    public void ExecuteNonQueryRecordsAffectedAreAssigned()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE B SET Y = 2" });

        batch.SetupResult(2);
        batch.SetupRecordsAffected(1, 1);

        batch.ExecuteNonQuery();

        Assert.Equal(1, batch.BatchCommands[0].RecordsAffected);
        Assert.Equal(1, batch.BatchCommands[1].RecordsAffected);
    }

    [Fact]
    public void ExecutedBatchCommandsAreRecorded()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE B SET Y = 2" });

        batch.SetupResult(2);

        batch.ExecuteNonQuery();

        Assert.Equal(2, batch.ExecutedBatchCommands.Count);
        Assert.Equal("UPDATE A SET X = 1", batch.ExecutedBatchCommands[0].CommandText);
        Assert.Equal("UPDATE B SET Y = 2", batch.ExecutedBatchCommands[1].CommandText);
    }

    [Fact]
    public void ExecutingCallbackIsInvoked()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });

        var mockBatch = batch;
        mockBatch.SetupResult(1);

        IReadOnlyList<ExecutedBatchCommand>? captured = null;
        mockBatch.Executing = c => captured = c;

        batch.ExecuteNonQuery();

        Assert.NotNull(captured);
        Assert.Single(captured);
        Assert.Equal("UPDATE A SET X = 1", captured[0].CommandText);
    }

    [Fact]
    public void ExecuteScalarReturnSetupResult()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "SELECT COUNT(*) FROM Test" });

        batch.SetupResult(42);

        var result = batch.ExecuteScalar();

        Assert.Equal(42, result);
    }

    [Fact]
    public void ExecuteReaderReturnsMockDataReader()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "SELECT Id FROM Test" });

        var columns = new[] { new MockColumn(typeof(int), "Id") };
        var rows = new List<object[]> { new object[] { 1 } };
        using var reader = new MockDataReader(columns, rows);

        batch.SetupResult(reader);

        using var result = batch.ExecuteReader();

        Assert.True(result.Read());
        Assert.Equal(1, result.GetInt32(0));
    }

    [Fact]
    public void ExecuteReaderAppliesBehavior()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "SELECT Id FROM Test" });

        using var reader = MockReaders.Employees();

        batch.SetupResult(reader);

        using (var result = batch.ExecuteReader(CommandBehavior.SingleRow | CommandBehavior.CloseConnection))
        {
            Assert.True(result.Read());
            Assert.False(result.Read());
        }

        Assert.Equal(ConnectionState.Closed, con.State);
    }

    [Fact]
    public async Task ExecuteNonQueryAsyncReturnSetupResult()
    {
        await using var con = new MockDbConnection();
        await con.OpenAsync();
        await using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });

        batch.SetupResult(1);

        var total = await batch.ExecuteNonQueryAsync();

        Assert.Equal(1, total);
    }

    [Fact]
    public void ThrowsWhenNoResultSetup()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });

        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
    }

    [Fact]
    public void ThrowsWhenConnectionIsNotOpen()
    {
        using var con = new MockDbConnection();
        using var batch = (MockDbBatch)con.CreateBatch();

        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" });

        batch.SetupResult(1);

        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        Assert.Empty(batch.ExecutedBatchCommands);
    }

    [Fact]
    public async Task ExecuteAsyncOnClosedConnectionReturnsFaultedTask()
    {
        await using var con = new MockDbConnection();
        await using var batch = con.CreateBatch();

        var nonQueryTask = batch.ExecuteNonQueryAsync();
        var scalarTask = batch.ExecuteScalarAsync();
        var readerTask = batch.ExecuteReaderAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => nonQueryTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => scalarTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => readerTask);
    }

    [Fact]
    public async Task AsyncWithCanceledTokenReturnsCanceledTask()
    {
        await using var con = new MockDbConnection();
        con.SetupBatch(static batch => batch.SetupResult(1));
        await con.OpenAsync();
        await using var batch = con.CreateBatch();
        var token = new CancellationToken(true);

        Assert.True(batch.PrepareAsync(token).IsCanceled);
        Assert.True(batch.ExecuteNonQueryAsync(token).IsCanceled);
        Assert.True(batch.ExecuteScalarAsync(token).IsCanceled);
        Assert.True(batch.ExecuteReaderAsync(token).IsCanceled);
        Assert.Equal(1, await batch.ExecuteNonQueryAsync(CancellationToken.None));
    }

    [Fact]
    public void CreateBatchReturnsSetupBatch()
    {
        using var con = new MockDbConnection();
        using var prepared = new MockDbBatch();
        prepared.SetupResult(2);
        con.SetupBatch(static batch => batch.SetupResult(1));
        con.SetupBatch(prepared);
        con.Open();

        using var batch1 = con.CreateBatch();
        using var batch2 = con.CreateBatch();
        using var batch3 = con.CreateBatch();

        Assert.Equal(1, batch1.ExecuteNonQuery());
        Assert.Same(prepared, batch2);
        Assert.Equal(2, batch2.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(() => batch3.ExecuteNonQuery());
    }

    [Fact]
    public void CreatedBatchesAreRecorded()
    {
        using var con = new MockDbConnection();
        con.SetupBatch(static batch => batch.SetupResult(1));

        using var batch1 = con.CreateBatch();
        using var batch2 = con.CreateBatch();

        Assert.Equal([batch1, batch2], con.Batches);
        Assert.All(con.Batches, x => Assert.Same(con, x.Connection));
    }

    [Fact]
    public void BatchCommandCanCreateParameter()
    {
        var cmd = new MockDbBatchCommand();
        Assert.True(cmd.CanCreateParameter);

        var param = cmd.CreateParameter();
        Assert.IsType<MockDbParameter>(param);
    }
}
