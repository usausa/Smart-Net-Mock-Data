namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Smart.Mock.Data.Internal;

public sealed class MockRepeatDbCommand : DbCommand
{
    private readonly object? result;

    protected override DbConnection? DbConnection { get; set; }

    protected override DbTransaction? DbTransaction { get; set; }

    [AllowNull]
    public override string CommandText { get => field ?? string.Empty; set; }

    public override int CommandTimeout { get; set; } = 30;

    public override CommandType CommandType { get; set; } = CommandType.Text;

    protected override DbParameterCollection DbParameterCollection => field ??= new MockDbParameterCollection();

    public override UpdateRowSource UpdatedRowSource { get; set; }

    public override bool DesignTimeVisible { get; set; }

    public MockRepeatDbCommand(object? result)
    {
        this.result = result;
    }

    public override void Prepare()
    {
    }

    public override void Cancel()
    {
    }

    protected override DbParameter CreateDbParameter() => new MockDbParameter();

    public override int ExecuteNonQuery()
    {
        ConnectionHelper.EnsureOpen(DbConnection);
        return ResultHelper.ToRecordsAffected(result);
    }

    public override object? ExecuteScalar()
    {
        ConnectionHelper.EnsureOpen(DbConnection);
        return result;
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        ConnectionHelper.EnsureOpen(DbConnection);
        return result is IRepeatDataReader reader ? reader.CreateReader(DbConnection, behavior) : ResultHelper.ToReader(result);
    }
}
