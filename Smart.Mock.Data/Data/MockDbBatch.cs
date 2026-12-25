namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;

using Smart.Mock.Data.Internal;

public sealed class ExecutedBatchCommand
{
    public string CommandText { get; }

    public CommandType CommandType { get; }

    public MockDbParameterCollection Parameters => field ??= [];

    public ExecutedBatchCommand(string commandText, CommandType commandType, MockDbParameterCollection parameters)
    {
        CommandText = commandText;
        CommandType = commandType;
        if (parameters.Count > 0)
        {
            Parameters = parameters.Clone();
        }
    }
}

public sealed class MockDbBatch : DbBatch
{
    private readonly List<ExecutedBatchCommand> executedBatchCommands = [];

    private readonly Queue<object?> setupedResults = new();

    private readonly Queue<int[]> setupedRecordsAffected = new();

    private readonly MockDbBatchCommandCollection batchCommands = [];

    public IList<ExecutedBatchCommand> ExecutedBatchCommands => executedBatchCommands;

    public Action<IReadOnlyList<ExecutedBatchCommand>>? Executing { get; set; }

    protected override DbConnection? DbConnection { get; set; }

    protected override DbTransaction? DbTransaction { get; set; }

    protected override DbBatchCommandCollection DbBatchCommands => batchCommands;

    public override int Timeout { get; set; } = 30;

    protected override DbBatchCommand CreateDbBatchCommand() => new MockDbBatchCommand();

    public override int ExecuteNonQuery() => ResultHelper.ToRecordsAffected(Execute());

    public override object? ExecuteScalar() => Execute();

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var reader = ResultHelper.ToReader(Execute());
        (reader as MockDataReader)?.Attach(DbConnection, behavior);
        return reader;
    }

    private object? Execute()
    {
        ConnectionHelper.EnsureExecutable(DbConnection, DbTransaction);
        var snapshot = CaptureAndRecord();
        AssignRecordsAffected();
        if (Executing is not null)
        {
            var values = batchCommands.Select(static x => ((MockDbBatchCommand)x).MockParameters.GetValues()).ToList();
            Executing(snapshot);
            for (var i = 0; i < Math.Min(batchCommands.Count, values.Count); i++)
            {
                ((MockDbBatchCommand)batchCommands[i]).MockParameters.SetOutputValues(snapshot[i].Parameters, values[i]);
            }
        }

        return setupedResults.TryDequeue(out var result)
            ? result
            : throw new InvalidOperationException("No result has been setup for this batch.");
    }

#pragma warning disable CA1031
    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<int>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteNonQuery());
        }
        catch (Exception ex)
        {
            return Task.FromException<int>(ex);
        }
    }

    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<object?>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteScalar());
        }
        catch (Exception ex)
        {
            return Task.FromException<object?>(ex);
        }
    }

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<DbDataReader>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteDbDataReader(behavior));
        }
        catch (Exception ex)
        {
            return Task.FromException<DbDataReader>(ex);
        }
    }
#pragma warning restore CA1031

    public override void Prepare()
    {
    }

    public override Task PrepareAsync(CancellationToken cancellationToken = default) =>
        cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

    public override void Cancel()
    {
    }

    public void SetupResult(object? result) => setupedResults.Enqueue(result);

    public void SetupRecordsAffected(params int[] recordsAffected) => setupedRecordsAffected.Enqueue(recordsAffected);

    private List<ExecutedBatchCommand> CaptureAndRecord()
    {
        var list = new List<ExecutedBatchCommand>(batchCommands.Count);
        foreach (var cmd in batchCommands)
        {
            var snapshot = new ExecutedBatchCommand(cmd.CommandText, cmd.CommandType, ((MockDbBatchCommand)cmd).MockParameters);
            executedBatchCommands.Add(snapshot);
            list.Add(snapshot);
        }

        return list;
    }

    private void AssignRecordsAffected()
    {
        if (setupedRecordsAffected.Count == 0)
        {
            return;
        }

        var values = setupedRecordsAffected.Dequeue();
        for (var i = 0; (i < batchCommands.Count) && (i < values.Length); i++)
        {
            ((MockDbBatchCommand)batchCommands[i]).SetRecordsAffected(values[i]);
        }
    }
}
