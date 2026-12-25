namespace Smart.Mock;

using System.Data;
using System.Data.Common;
using System.Reflection.Metadata;

using Smart.Mock.Contracts;
using Smart.Mock.Data;

public sealed class DataReaderTests
{
    [Fact]
    public void ThrowsWhenReaderIsClosed()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1]]);
        reader.Close();

        Assert.Throws<InvalidOperationException>(() => reader.HasRows);
        Assert.Throws<InvalidOperationException>(() => reader.Depth);
        Assert.Contains("closed", Assert.Throws<InvalidOperationException>(() => reader.GetInt32(0)).Message, StringComparison.Ordinal);
        Assert.Contains("closed", Assert.Throws<InvalidOperationException>(() => reader.GetName(0)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThrowsIndexOutOfRangeWhenOrdinalIsOutOfRange()
    {
        using var reader = MockReaders.Employees();
        Assert.True(reader.Read());

        Assert.Throws<IndexOutOfRangeException>(() => reader.GetValue(4));
        Assert.Throws<IndexOutOfRangeException>(() => reader.IsDBNull(-1));
        Assert.Throws<IndexOutOfRangeException>(() => reader.GetName(4));
    }

    [Fact]
    public void ThrowsWhenRowIsShorterThanColumns() =>
        Assert.Throws<ArgumentOutOfRangeException>(static () => new MockDataReader([new MockColumn(typeof(int), "Id"), new MockColumn(typeof(string), "Name")], [[1]]));

    [Fact]
    public void ValuesBeyondColumnsAreIgnored()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1, "Employee1"], [2, "Employee2"]]);

        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetValues(new object[2]));
        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetInt32(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void RowsCanBeSequenceOfStringArrays()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(string), "Name")], Enumerable.Range(1, 2).Select(static x => new[] { $"Employee{x}" }));

        Assert.True(reader.Read());
        Assert.Equal("Employee1", reader.GetString(0));
        Assert.True(reader.Read());
        Assert.Equal("Employee2", reader.GetString(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void ColumnIsUnderlyingTypeAndValue()
    {
        MockColumn[] columns = [new(typeof(int?), "Age"), new(typeof(DayOfWeek), "Day"), new(typeof(PrimitiveTypeCode?), "Code")];
        object[][] rows = [[20, DayOfWeek.Friday, PrimitiveTypeCode.Int32], [null!, DBNull.Value, null!], [30, DayOfWeek.Monday, PrimitiveTypeCode.Byte]];
        using var reader = new MockDataReader(columns, rows);
        reader.Append(columns, rows);

        AssertUnderlyingTypeAndValue(reader);
        Assert.True(reader.NextResult());
        AssertUnderlyingTypeAndValue(reader);
    }

    private static void AssertUnderlyingTypeAndValue(MockDataReader reader)
    {
        Assert.Equal(typeof(int), reader.GetFieldType(0));
        Assert.Equal(typeof(int), reader.GetFieldType(1));
        Assert.Equal(typeof(byte), reader.GetFieldType(2));
        Assert.True(reader.Read());
        Assert.Equal(20, reader.GetInt32(0));
        Assert.Equal(5, reader.GetValue(1));
        Assert.Equal((byte)PrimitiveTypeCode.Int32, reader.GetByte(2));
        Assert.True(reader.Read());
        Assert.True(reader.IsDBNull(0));
        Assert.Equal(DBNull.Value, reader[0]);
        Assert.True(reader.IsDBNull(1));
        Assert.True(reader.IsDBNull(2));
        Assert.True(reader.Read());
        Assert.Equal(30, reader.GetInt32(0));
        Assert.Equal(1, reader.GetValue(1));
        Assert.Equal((byte)PrimitiveTypeCode.Byte, reader.GetByte(2));
    }

    [Fact]
    public void GetCharsReadsCharArray()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(char[]), "Value")], [["abcd".ToCharArray()]]);
        var buffer = new char[2];
        Assert.True(reader.Read());

        Assert.Equal(4, reader.GetChars(0, 0, null, 0, 0));
        Assert.Equal(2, reader.GetChars(0, 1, buffer, 0, 2));
        Assert.Equal("bc", new string(buffer));
    }

    [Fact]
    public void GetValuesCopiesUpToArrayLength()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id"), new MockColumn(typeof(string), "Name")], [[1, "Employee1"]]);
        var values = new object[1];
        Assert.True(reader.Read());

        Assert.Equal(1, reader.GetValues(values));
        Assert.Equal(1, values[0]);
    }

    [Fact]
    public void GetValuesWithEmptyArrayReadsNothing()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1]]);
        Assert.True(reader.Read());

        Assert.Equal(0, reader.GetValues([]));
        Assert.Equal(1, reader.GetInt32(0));
    }

    [Fact]
    public void GetOrdinalReturnsFirstOfSameName()
    {
        using var reader = new MockDataReader(
            [new MockColumn(typeof(int), "name"), new MockColumn(typeof(int), "NAME"), new MockColumn(typeof(int), "Id"), new MockColumn(typeof(int), "Id")],
            [[1, 2, 3, 4]]);

        Assert.Equal(0, reader.GetOrdinal("Name"));
        Assert.Equal(2, reader.GetOrdinal("Id"));
        Assert.Equal(2, reader.GetOrdinal("ID"));
    }

    [Fact]
    public void ThrowsWhenColumnNameIsNotFound()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1]]);

        Assert.Contains("'None'", Assert.Throws<IndexOutOfRangeException>(() => reader.GetOrdinal("None")).Message, StringComparison.Ordinal);
        Assert.Throws<IndexOutOfRangeException>(() => reader["None"]);
    }

    [Fact]
    public void SchemaTableIsNullWhenNoResult()
    {
        using var reader = MockReaders.Employees();
        using var empty = new MockDataReader([], []);
        Assert.True(reader.NextResult());
        Assert.False(reader.NextResult());

        Assert.Null(reader.GetSchemaTable());
        Assert.Empty(reader.GetColumnSchema());
        Assert.Null(empty.GetSchemaTable());
    }

    [Fact]
    public void AllowDbNullIsDeterminedByTypeAndValues()
    {
        using var reader = new MockDataReader(
            [new MockColumn(typeof(int), "Id"), new MockColumn(typeof(int?), "Age"), new MockColumn(typeof(string), "Name"), new MockColumn(typeof(DayOfWeek?), "Day"), new MockColumn(typeof(int), "Total")],
            [[1, 20, "Employee1", DayOfWeek.Friday, 3], [2, 30, "Employee2", DayOfWeek.Monday, null!]]);

        Assert.Equal([false, true, true, true, true], reader.GetColumnSchema().Select(static x => x.AllowDBNull));
    }

    [Fact]
    public void SchemaTableHasOnlyColumnsCommonToProviders()
    {
        using var reader = MockReaders.Employees();
        using var table = reader.GetSchemaTable()!;

        Assert.Equal(
            [
                "ColumnName",
                "ColumnOrdinal",
                "ColumnSize",
                "NumericPrecision",
                "NumericScale",
                "IsUnique",
                "IsKey",
                "BaseCatalogName",
                "BaseColumnName",
                "BaseSchemaName",
                "BaseTableName",
                "DataType",
                "AllowDBNull",
                "IsAliased",
                "IsExpression",
                "IsAutoIncrement",
                "IsLong"
            ],
            table.Columns.Cast<DataColumn>().Select(static x => x.ColumnName));
    }

    [Fact]
    public void UnknownSchemaValuesAreNull()
    {
        using var reader = MockReaders.Employees();
        using var table = reader.GetSchemaTable()!;
        var known = new[] { SchemaTableColumn.ColumnName, SchemaTableColumn.ColumnOrdinal, SchemaTableColumn.ColumnSize, SchemaTableColumn.DataType, SchemaTableColumn.AllowDBNull };

        Assert.All(
            table.Rows.Cast<DataRow>(),
            x => Assert.Equal(known, table.Columns.Cast<DataColumn>().Where(c => !x.IsNull(c)).Select(static c => c.ColumnName)));
        Assert.All(table.Rows.Cast<DataRow>(), static x => Assert.Equal(-1, x[SchemaTableColumn.ColumnSize]));
    }

    [Fact]
    public void ResetRestoresFirstResult()
    {
        using var reader = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1]]);
        reader.Append([new MockColumn(typeof(string), "Name")], [["Employee1"]]);
        Assert.True(reader.NextResult());
        Assert.False(reader.NextResult());
        reader.Close();

        reader.Reset();

        Assert.False(reader.IsClosed);
        Assert.Equal("Id", reader.GetName(0));
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt32(reader.GetOrdinal("Id")));
        Assert.True(reader.NextResult());
        Assert.Equal("Name", reader.GetName(0));
    }

    [Fact]
    public void ResetRestoresDefaultBehavior()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var result = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1], [2]]);
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(result);
        using var reader = cmd.ExecuteReader(CommandBehavior.SingleRow | CommandBehavior.CloseConnection);

        result.Reset();

        Assert.True(reader.Read());
        Assert.True(reader.Read());
        reader.Close();
        Assert.Equal(ConnectionState.Open, con.State);
    }

    [Fact]
    public void ReaderAfterLastResultHasNoRow()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var result = new MockDataReader([new MockColumn(typeof(int), "Id")], [[1]]);
        Assert.False(result.NextResult());
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(result);
        using var reader = cmd.ExecuteReader();

        Assert.False(reader.HasRows);
        Assert.False(reader.Read());
    }

    [Fact]
    public void SingleRowOfEmptyResultHasNoRow()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var result = new MockDataReader([new MockColumn(typeof(int), "Id")], []);
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(result);
        using var reader = cmd.ExecuteReader(CommandBehavior.SingleRow);

        Assert.False(reader.HasRows);
        Assert.False(reader.Read());
    }
}
