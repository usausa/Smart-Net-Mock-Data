namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

public sealed class MockDbParameter : DbParameter
{
    private bool hasDbType;

    public override DbType DbType
    {
        get => hasDbType ? field : InferDbType(Value);
        set
        {
            field = value;
            hasDbType = true;
        }
    }

    private static DbType InferDbType(object? value) => value switch
    {
        byte[] => DbType.Binary,
        char[] => DbType.String,
        Guid => DbType.Guid,
        DateTimeOffset => DbType.DateTimeOffset,
        DateOnly => DbType.Date,
        TimeOnly or TimeSpan => DbType.Time,
        _ => Convert.GetTypeCode(value) switch
        {
            TypeCode.Object => DbType.Object,
            TypeCode.Boolean => DbType.Boolean,
            TypeCode.SByte => DbType.SByte,
            TypeCode.Byte => DbType.Byte,
            TypeCode.Int16 => DbType.Int16,
            TypeCode.UInt16 => DbType.UInt16,
            TypeCode.Int32 => DbType.Int32,
            TypeCode.UInt32 => DbType.UInt32,
            TypeCode.Int64 => DbType.Int64,
            TypeCode.UInt64 => DbType.UInt64,
            TypeCode.Single => DbType.Single,
            TypeCode.Double => DbType.Double,
            TypeCode.Decimal => DbType.Decimal,
            TypeCode.DateTime => DbType.DateTime,
            _ => DbType.String
        }
    };

    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    public override bool IsNullable { get; set; }

    [AllowNull]
    public override string ParameterName { get => field ?? string.Empty; set; }

    [AllowNull]
    public override string SourceColumn { get => field ?? string.Empty; set; }

    public override object? Value { get; set; }

    public override bool SourceColumnNullMapping { get; set; }

    public override int Size { get; set; }

    public override void ResetDbType() => hasDbType = false;

    internal MockDbParameter Clone()
    {
        var parameter = new MockDbParameter
        {
            Direction = Direction,
            IsNullable = IsNullable,
            ParameterName = ParameterName,
            SourceColumn = SourceColumn,
            Value = Value is Array array ? array.Clone() : Value,
            SourceColumnNullMapping = SourceColumnNullMapping,
            Size = Size
        };
        if (hasDbType)
        {
            parameter.DbType = DbType;
        }

        return parameter;
    }
}
