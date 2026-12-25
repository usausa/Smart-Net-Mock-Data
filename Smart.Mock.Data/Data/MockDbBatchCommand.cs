namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

#pragma warning disable IDE0032
public sealed class MockDbBatchCommand : DbBatchCommand
{
    private readonly MockDbParameterCollection parameters = [];

    private int recordsAffected;

    [AllowNull]
    public override string CommandText { get => field ?? string.Empty; set; }

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override int RecordsAffected => recordsAffected;

    internal void SetRecordsAffected(int value) => recordsAffected = value;

    protected override DbParameterCollection DbParameterCollection => parameters;

    internal MockDbParameterCollection MockParameters => parameters;

    public override bool CanCreateParameter => true;

    public override DbParameter CreateParameter() => new MockDbParameter();
}
#pragma warning restore IDE0032
