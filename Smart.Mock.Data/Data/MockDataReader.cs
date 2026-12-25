namespace Smart.Mock.Data;

using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

public sealed class MockColumn
{
    public Type DataType { get; }

    public string Name { get; }

    internal bool IsEnum { get; }

    internal bool IsNullable { get; }

    public MockColumn(Type dataType, string name)
    {
        var underlyingType = Nullable.GetUnderlyingType(dataType);
        var type = underlyingType ?? dataType;
        IsNullable = underlyingType is not null;
        IsEnum = type.IsEnum;
        DataType = IsEnum ? Enum.GetUnderlyingType(type) : type;
        Name = new string(name.AsSpan());    // Ensure distinct string instance
    }
}

#pragma warning disable IDE0032
#pragma warning disable CA1010
public sealed class MockDataReader : DbDataReader, IRepeatDataReader
{
    private const long PartiallyRead = (1L << 32) + 1;
    private const long FullyRead = (2L << 32) + 1;
    private const long Unordered = Int32.MinValue + 1L;

    private readonly List<ResultSet> results;

    private ResultSet currentResult;

    private object[] currentValues;

    private CommandBehavior currentBehavior;

    private DbConnection? currentConnection;

    private bool closed;

    private int resultIndex;

    private int columnCount;

    private int rowStart;

    private int valueLimit;

    private long nextPosition;

    private long checkedOffset;

    private long readOffset;

    private int partialLength;

    public override bool IsClosed => closed;

    public override int Depth
    {
        get
        {
            EnsureNotClosed();
            return 0;
        }
    }

    public override int FieldCount
    {
        get
        {
            EnsureNotClosed();
            return columnCount;
        }
    }

    public override int RecordsAffected => -1;

    public override bool HasRows
    {
        get
        {
            EnsureNotClosed();
            return valueLimit > 0;
        }
    }

    public override object this[int ordinal] => GetValue(ordinal);

    public override object this[string name] => ReadColumn(currentResult.Ordinals.TryGetValue(name, out var ordinal) ? ordinal : FindOrdinal(name), true);

    public MockDataReader(MockColumn[] columns, IEnumerable<object[]> rows)
        : this([new ResultSet(columns, rows)], null, CommandBehavior.Default)
    {
    }

    private MockDataReader(List<ResultSet> results, DbConnection? connection, CommandBehavior behavior)
    {
        this.results = results;
        MoveToResult(0);
        SetBehavior(connection, behavior);
    }

    public DbDataReader CreateReader(DbConnection? connection, CommandBehavior behavior) => new MockDataReader(results, connection, behavior);

    public MockDataReader Append(MockColumn[] columns, IEnumerable<object[]> rows)
    {
        results.Add(new ResultSet(columns, rows));
        return this;
    }

    public void Reset()
    {
        closed = false;
        MoveToResult(0);
        SetBehavior(null, CommandBehavior.Default);
    }

    [MemberNotNull(nameof(currentResult), nameof(currentValues))]
    private void MoveToResult(int index)
    {
        resultIndex = index;
        currentResult = results[index];
        currentValues = currentResult.Values;
        columnCount = currentResult.Columns.Length;
        rowStart = -columnCount;
        nextPosition = 0;
    }

    internal void Attach(DbConnection? connection, CommandBehavior behavior)
    {
        SetBehavior(connection, behavior);
        (connection as MockDbConnection)?.SetReader(this);
    }

    internal bool IsOpenOn(DbConnection connection) => !closed && (currentConnection == connection);

    private void SetBehavior(DbConnection? connection, CommandBehavior behavior)
    {
        currentBehavior = behavior;
        currentConnection = connection;
        (checkedOffset, readOffset) = (behavior & CommandBehavior.SequentialAccess) != 0 ? (0, FullyRead) : (Unordered, Unordered);
        valueLimit = GetValueLimit();
    }

    private int GetValueLimit()
    {
        if ((columnCount == 0) || ((currentBehavior & CommandBehavior.SchemaOnly) != 0))
        {
            return 0;
        }

        return (currentBehavior & CommandBehavior.SingleRow) != 0 ? Math.Min(currentValues.Length, columnCount) : currentValues.Length;
    }

    public override void Close()
    {
        if (!closed)
        {
            closed = true;
            ClearResult();
            if ((currentBehavior & CommandBehavior.CloseConnection) != 0)
            {
                currentConnection?.Close();
            }
        }

        base.Close();
    }

    private void ClearResult()
    {
        columnCount = 0;
        rowStart = currentValues.Length;
        valueLimit = 0;
    }

    private void EnsureNotClosed()
    {
        if (closed)
        {
            throw new InvalidOperationException("The reader is closed.");
        }
    }

    public override IEnumerator GetEnumerator() => new DbEnumerator(this, false);

    public override bool NextResult()
    {
        EnsureNotClosed();

        if ((resultIndex < results.Count - 1) && ((currentBehavior & (CommandBehavior.SingleResult | CommandBehavior.SingleRow)) == 0))
        {
            MoveToResult(resultIndex + 1);
            valueLimit = GetValueLimit();
            return true;
        }

        ClearResult();
        return false;
    }

    public override bool Read()
    {
        var start = rowStart + columnCount;
        if (start < valueLimit)
        {
            rowStart = start;
            return true;
        }

        EnsureNotClosed();
        rowStart = currentValues.Length;
        return false;
    }

    public override bool IsDBNull(int ordinal) => ReadValue(ordinal, false) == DBNull.Value;

    private object ReadValue(int ordinal, bool read) =>
        (uint)ordinal < (uint)columnCount ? ReadColumn(ordinal, read) : ReadPassedValue(ordinal, read);

    private object ReadColumn(int ordinal, bool read)
    {
        var values = currentValues;
        var index = rowStart + ordinal;
        if (((uint)index < (uint)values.Length) && (index >= (int)nextPosition))
        {
            nextPosition = (uint)index + (read ? readOffset : checkedOffset);
            return values[index];
        }

        return ReadPassedValue(ordinal, read);
    }

    private object ReadPassedValue(int ordinal, bool read)
    {
        var value = GetCurrentValue(ordinal);
        var position = nextPosition - (rowStart + ordinal);
        if (((position != PartiallyRead) && (position != FullyRead)) || (read && (value != DBNull.Value)))
        {
            ThrowPassed(ordinal);
        }

        return value;
    }

    [DoesNotReturn]
    private void ThrowPassed(int ordinal) =>
        throw new InvalidOperationException($"Column '{currentResult.Columns[ordinal].Name}' has already been passed. Columns must be read in order with CommandBehavior.SequentialAccess.");

    private object GetCurrentValue(int ordinal)
    {
        if ((uint)rowStart >= (uint)currentValues.Length)
        {
            EnsureNotClosed();
            throw new InvalidOperationException("No data exists for the row.");
        }

        return new ReadOnlySpan<object>(currentValues, rowStart, columnCount)[ordinal];
    }

    private MockColumn[] CurrentColumns => columnCount > 0 ? currentResult.Columns : ThrowNoResult();

    [DoesNotReturn]
    private MockColumn[] ThrowNoResult()
    {
        EnsureNotClosed();
        throw new InvalidOperationException("No result set exists.");
    }

    public override string GetDataTypeName(int ordinal) => CurrentColumns[ordinal].DataType.Name;

    public override Type GetFieldType(int ordinal) => CurrentColumns[ordinal].DataType;

    public override string GetName(int ordinal) => CurrentColumns[ordinal].Name;

    public override int GetOrdinal(string name) =>
        currentResult.Ordinals.TryGetValue(name, out var ordinal) && (ordinal < columnCount) ? ordinal : FindOrdinal(name);

    private int FindOrdinal(string name)
    {
        var columns = CurrentColumns;
        for (var i = 0; i < columns.Length; i++)
        {
            if (String.Equals(columns[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

#pragma warning disable CA2201
        throw new IndexOutOfRangeException($"Column '{name}' is not found.");
#pragma warning restore CA2201
    }

    public override DataTable? GetSchemaTable()
    {
        EnsureNotClosed();
        return columnCount > 0 ? currentResult.CreateSchemaTable() : null;
    }

    public override object GetValue(int ordinal) => ReadValue(ordinal, true);

    public override int GetValues(object[] values)
    {
        _ = GetValue(0);
        var length = Math.Min(values.Length, columnCount);
        Array.Copy(currentValues, rowStart, values, 0, length);
        nextPosition = rowStart + length - 1 + readOffset;
        return length;
    }

    public override bool GetBoolean(int ordinal) => (bool)GetValue(ordinal);

    public override byte GetByte(int ordinal) => (byte)GetValue(ordinal);

    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) =>
        CopyValue((byte[])GetCurrentValue(ordinal), ordinal, dataOffset, buffer, bufferOffset, length);

    private long CopyValue<T>(ReadOnlySpan<T> value, int ordinal, long dataOffset, T[]? buffer, int bufferOffset, int length)
    {
        var offset = (int)Math.Min(dataOffset, value.Length);
        var source = value[offset..];
        var count = buffer is null ? 0 : Math.Min(source.Length, length);
        var index = rowStart + ordinal;
        if ((index < (int)nextPosition) && ((index + PartiallyRead != nextPosition) || (offset < partialLength)))
        {
            ThrowPassed(ordinal);
        }

        if (buffer is not null)
        {
            source[..count].CopyTo(buffer.AsSpan(bufferOffset, count));
        }

        nextPosition = index + (readOffset == FullyRead ? PartiallyRead : Unordered);
        partialLength = offset + count;
        return buffer is null ? value.Length : count;
    }

    public override char GetChar(int ordinal) => (char)GetValue(ordinal);

    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length)
    {
        var value = GetCurrentValue(ordinal);
        return CopyValue(value is char[] chars ? chars.AsSpan() : (string)value, ordinal, dataOffset, buffer, bufferOffset, length);
    }

    public override DateTime GetDateTime(int ordinal) => (DateTime)GetValue(ordinal);

    public override decimal GetDecimal(int ordinal) => (decimal)GetValue(ordinal);

    public override double GetDouble(int ordinal) => (double)GetValue(ordinal);

    public override float GetFloat(int ordinal) => (float)GetValue(ordinal);

    public override Guid GetGuid(int ordinal) => (Guid)GetValue(ordinal);

    public override short GetInt16(int ordinal) => (short)GetValue(ordinal);

    public override int GetInt32(int ordinal) => (int)GetValue(ordinal);

    public override long GetInt64(int ordinal) => (long)GetValue(ordinal);

    public override string GetString(int ordinal) => (string)GetValue(ordinal);

    private sealed class ResultSet
    {
        public MockColumn[] Columns { get; }

        public Dictionary<string, int> Ordinals => field ??= BuildOrdinals(Columns, StringComparer.OrdinalIgnoreCase);

        public object[] Values { get; }

        public ResultSet(MockColumn[] columns, IEnumerable<object?[]> rows)
        {
            Columns = columns;
            Values = BuildValues(columns, rows);
        }

        private static Dictionary<string, int> BuildOrdinals(MockColumn[] columns, StringComparer comparer)
        {
            var ordinals = new Dictionary<string, int>(columns.Length, comparer);
            for (var i = 0; i < columns.Length; i++)
            {
                var name = columns[i].Name;
                if (!ordinals.TryAdd(name, i) && (columns[ordinals[name]].Name != name))
                {
                    return BuildOrdinals(columns, StringComparer.Ordinal);
                }
            }

            return ordinals;
        }

        private static object[] BuildValues(MockColumn[] columns, IEnumerable<object?[]> rows)
        {
            var source = rows as object?[][] ?? [.. rows];
            var values = new object?[source.Length * columns.Length];
            for (var i = 0; i < source.Length; i++)
            {
                new ReadOnlySpan<object?>(source[i], 0, columns.Length).CopyTo(values.AsSpan(i * columns.Length));
            }

            foreach (ref var value in values.AsSpan())
            {
                value ??= DBNull.Value;
            }

            for (var i = 0; i < columns.Length; i++)
            {
                if (columns[i].IsEnum)
                {
                    ConvertEnums(values, i, columns.Length);
                }
            }

            return values!;
        }

        private static void ConvertEnums(object?[] values, int start, int step)
        {
            for (var i = start; i < values.Length; i += step)
            {
                if (values[i] is Enum value)
                {
                    values[i] = Convert.ChangeType(value, value.GetTypeCode(), CultureInfo.InvariantCulture);
                }
            }
        }

        public DataTable CreateSchemaTable()
        {
            var table = new DataTable("SchemaTable") { Locale = CultureInfo.InvariantCulture };
            table.Columns.Add(SchemaTableColumn.ColumnName, typeof(string));
            table.Columns.Add(SchemaTableColumn.ColumnOrdinal, typeof(int));
            table.Columns.Add(SchemaTableColumn.ColumnSize, typeof(int));
            table.Columns.Add(SchemaTableColumn.NumericPrecision, typeof(short));
            table.Columns.Add(SchemaTableColumn.NumericScale, typeof(short));
            table.Columns.Add(SchemaTableColumn.IsUnique, typeof(bool));
            table.Columns.Add(SchemaTableColumn.IsKey, typeof(bool));
            table.Columns.Add(SchemaTableOptionalColumn.BaseCatalogName, typeof(string));
            table.Columns.Add(SchemaTableColumn.BaseColumnName, typeof(string));
            table.Columns.Add(SchemaTableColumn.BaseSchemaName, typeof(string));
            table.Columns.Add(SchemaTableColumn.BaseTableName, typeof(string));
            table.Columns.Add(SchemaTableColumn.DataType, typeof(Type));
            table.Columns.Add(SchemaTableColumn.AllowDBNull, typeof(bool));
            table.Columns.Add(SchemaTableColumn.IsAliased, typeof(bool));
            table.Columns.Add(SchemaTableColumn.IsExpression, typeof(bool));
            table.Columns.Add(SchemaTableOptionalColumn.IsAutoIncrement, typeof(bool));
            table.Columns.Add(SchemaTableColumn.IsLong, typeof(bool));

            for (var i = 0; i < Columns.Length; i++)
            {
                var column = Columns[i];
                var row = table.NewRow();
                row[SchemaTableColumn.ColumnName] = column.Name;
                row[SchemaTableColumn.ColumnOrdinal] = i;
                row[SchemaTableColumn.ColumnSize] = -1;
                row[SchemaTableColumn.DataType] = column.DataType;
                row[SchemaTableColumn.AllowDBNull] = column.IsNullable || !column.DataType.IsValueType || HasNull(i);
                table.Rows.Add(row);
            }

            return table;
        }

        private bool HasNull(int ordinal)
        {
            for (var i = ordinal; i < Values.Length; i += Columns.Length)
            {
                if (Values[i] == DBNull.Value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#pragma warning restore CA1010
#pragma warning restore IDE0032
