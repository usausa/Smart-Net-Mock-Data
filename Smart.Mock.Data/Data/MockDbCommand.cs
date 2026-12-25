namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Smart.Mock.Data.Internal;

public sealed class ExecutedCommand
{
    public string CommandText { get; }

    public int CommandTimeout { get; }

    public CommandType CommandType { get; }

    public MockDbParameterCollection Parameters => field ??= [];

    public ExecutedCommand(string commandText, int commandTimeout, CommandType commandType, MockDbParameterCollection parameters)
    {
        CommandText = commandText;
        CommandTimeout = commandTimeout;
        CommandType = commandType;
        if (parameters.Count > 0)
        {
            Parameters = parameters.Clone();
        }
    }
}

public sealed class MockDbCommand : DbCommand
{
    private readonly List<ExecutedCommand> executedCommands = [];

    private readonly Queue<object?> setupedResults = new();

    private readonly MockDbParameterCollection parameters = [];

    public IList<ExecutedCommand> ExecutedCommands => executedCommands;

    public Action<ExecutedCommand>? Executing { get; set; }

    protected override DbConnection? DbConnection { get; set; }

    protected override DbTransaction? DbTransaction { get; set; }

    [AllowNull]
    public override string CommandText { get => field ?? string.Empty; set; }

    public override int CommandTimeout { get; set; } = 30;

    public override CommandType CommandType { get; set; } = CommandType.Text;

    protected override DbParameterCollection DbParameterCollection => parameters;

    public override UpdateRowSource UpdatedRowSource { get; set; }

    public override bool DesignTimeVisible { get; set; }

    public override void Prepare()
    {
    }

    public override void Cancel()
    {
    }

    protected override DbParameter CreateDbParameter() => new MockDbParameter();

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
        var command = new ExecutedCommand(CommandText, CommandTimeout, CommandType, parameters);
        executedCommands.Add(command);
        if (Executing is not null)
        {
            var values = parameters.GetValues();
            Executing(command);
            parameters.SetOutputValues(command.Parameters, values);
        }

        return setupedResults.TryDequeue(out var result)
            ? result
            : throw new InvalidOperationException("No result has been setup for this command.");
    }

    public void SetupResult(object? result)
    {
        setupedResults.Enqueue(result);
    }
}
