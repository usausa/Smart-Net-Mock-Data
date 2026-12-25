namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;

public abstract class DataReaderContractTests(IContractProvider provider)
{
    [Fact]
    public void ValueBeforeReadThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        AssertNoRow(reader);
    }

    [Fact]
    public void ValueAfterEndThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.True(reader.Read());
        Assert.True(reader.Read());
        Assert.False(reader.Read());
        Assert.False(reader.Read());

        AssertNoRow(reader);
    }

    [Fact]
    public void OrdinalOutOfRangeThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.True(reader.Read());
        AssertOutOfRange(reader, 4);
        Assert.True(reader.Read());
        AssertOutOfRange(reader, -1);
    }

    [Fact]
    public void NextResultMovesToNextResult()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.Equal(4, reader.FieldCount);
        Assert.True(reader.Read());
        Assert.True(reader.NextResult());

        Assert.Equal(2, reader.FieldCount);
        Assert.Equal("Total", reader.GetName(0));
        Assert.Equal(1, reader.GetOrdinal("Id"));
        Assert.Throws<InvalidOperationException>(() => reader.GetValue(0));
        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetInt64(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void NoResultAfterLastNextResult()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.True(reader.Read());
        Assert.True(reader.NextResult());
        Assert.False(reader.NextResult());

        Assert.Equal(-1, reader.RecordsAffected);
        Assert.Equal(0, reader.FieldCount);
        Assert.False(reader.HasRows);
        Assert.False(reader.Read());
        Assert.False(reader.NextResult());
        AssertNoResult(reader);
        AssertNoRow(reader);
    }

    [Fact]
    public void ClosedReaderThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.True(reader.Read());
        reader.Close();

        Assert.True(reader.IsClosed);
        Assert.Equal(-1, reader.RecordsAffected);
        Assert.Throws<InvalidOperationException>(() => reader.FieldCount);
        Assert.Throws<InvalidOperationException>(() => reader.Read());
        Assert.Throws<InvalidOperationException>(() => reader.NextResult());
        Assert.Throws<InvalidOperationException>(reader.GetSchemaTable);
        AssertNoResult(reader);
        AssertNoRow(reader);
    }

    [Fact]
    public void ClosedReaderIsNotReopenedByNextExecution()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader1 = cmd.ExecuteReader();
        reader1.Close();

        using var reader2 = cmd.ExecuteReader();

        Assert.True(reader2.Read());
        Assert.True(reader1.IsClosed);
        Assert.Throws<InvalidOperationException>(() => reader1.Read());
    }

    [Fact]
    public async Task ReadAsyncOnClosedReaderReturnsFaultedTask()
    {
        await using var con = provider.CreateConnection();
        await con.OpenAsync(TestContext.Current.CancellationToken);
        await using var cmd = provider.CreateReaderCommand(con);
        await using var reader = await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        await reader.CloseAsync();

        var readTask = reader.ReadAsync(TestContext.Current.CancellationToken);
        var nextResultTask = reader.NextResultAsync(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() => readTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => nextResultTask);
    }

    [Fact]
    public void RecordsAffectedOfQueryIsMinusOne()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.Equal(-1, reader.RecordsAffected);
        Assert.True(reader.Read());
        Assert.True(reader.NextResult());
        Assert.False(reader.NextResult());
        Assert.Equal(-1, reader.RecordsAffected);
        reader.Close();
        Assert.Equal(-1, reader.RecordsAffected);
    }

    [Fact]
    public void ColumnNameIsSearchedExactlyFirst()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        Assert.Equal(1, reader.GetOrdinal("Name"));
        Assert.Equal(3, reader.GetOrdinal("NAME"));
        Assert.Equal(0, reader.GetOrdinal("id"));
        Assert.True(reader.Read());
        Assert.Equal("EMPLOYEE1", reader["NAME"]);
    }

    [Fact]
    public void SchemaTableDescribesColumns()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();

        AssertSchema(reader, ("Id", typeof(long)), ("Name", typeof(string)), ("Image", typeof(byte[])), ("NAME", typeof(string)));
        Assert.True(reader.Read());
        AssertSchema(reader, ("Id", typeof(long)), ("Name", typeof(string)), ("Image", typeof(byte[])), ("NAME", typeof(string)));
        Assert.True(reader.NextResult());
        AssertSchema(reader, ("Total", typeof(long)), ("Id", typeof(long)));
    }

    private static void AssertSchema(DbDataReader reader, params (string Name, Type Type)[] columns)
    {
        using var table = reader.GetSchemaTable()!;
        var rows = table.Rows.Cast<DataRow>().ToList();

        Assert.Equal("SchemaTable", table.TableName);
        Assert.Equal(columns.Select(static x => x.Name), rows.Select(static x => (string)x[SchemaTableColumn.ColumnName]));
        Assert.Equal(Enumerable.Range(0, columns.Length), rows.Select(static x => (int)x[SchemaTableColumn.ColumnOrdinal]));
        Assert.Equal(columns.Select(static x => x.Type), rows.Select(static x => (Type)x[SchemaTableColumn.DataType]));
        Assert.Equal(columns.Select(static x => x.Name), reader.GetColumnSchema().Select(static x => x.ColumnName));
    }

    [Fact]
    public void SchemaTableHasColumnsOfMock()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        using var mock = MockReaders.Employees();

        using var table = reader.GetSchemaTable()!;
        using var expected = mock.GetSchemaTable()!;

        Assert.All(expected.Columns.Cast<DataColumn>(), x => Assert.Equal(x.DataType, table.Columns[x.ColumnName]?.DataType));
    }

    [Fact]
    public void DataTableCanBeLoaded()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        using var table = new DataTable();
        using var total = new DataTable();

        table.Load(reader);
        total.Load(reader);

        Assert.Equal(["Id", "Name", "Image", "NAME1"], table.Columns.Cast<DataColumn>().Select(static x => x.ColumnName));
        Assert.Equal([1L, "Employee1", new byte[] { 1, 2, 3, 4 }, "EMPLOYEE1"], table.Rows[0].ItemArray);
        Assert.Equal([2L, DBNull.Value, DBNull.Value, "EMPLOYEE2"], table.Rows[1].ItemArray);
        Assert.Equal([2L, 1L], Assert.Single(total.Rows.Cast<DataRow>()).ItemArray);
        Assert.True(reader.IsClosed);
    }

    [Fact]
    public void GetValuesCopiesRow()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        var values = new object[5];
        Assert.True(reader.Read());
        Assert.True(reader.Read());

        Assert.Equal(4, reader.GetValues(values));
        Assert.Equal([2L, DBNull.Value, DBNull.Value, "EMPLOYEE2", null!], values);
    }

    [Fact]
    public void GetBytesWithoutBufferReturnsLength()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        Assert.True(reader.Read());

        Assert.Equal(4, reader.GetBytes(2, 0, null, 0, 0));
        Assert.Equal(4, reader.GetBytes(2, 1, null, 0, 0));
        Assert.Equal(4, reader.GetBytes(2, 0, null, 0, 2));
    }

    [Fact]
    public void GetBytesCopiesRange()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        var buffer = new byte[6];
        Assert.True(reader.Read());

        Assert.Equal(2, reader.GetBytes(2, 1, buffer, 2, 2));
        Assert.Equal("000002030000", Convert.ToHexString(buffer));
        Assert.Equal(3, reader.GetBytes(2, 1, buffer, 0, 6));
        Assert.Equal("020304030000", Convert.ToHexString(buffer));
        Assert.Equal(0, reader.GetBytes(2, 4, buffer, 0, 6));
        Assert.Equal(0, reader.GetBytes(2, 5, buffer, 0, 6));
        Assert.Equal("020304030000", Convert.ToHexString(buffer));
    }

    [Fact]
    public void GetBytesOutOfRangeThrows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        var buffer = new byte[4];
        Assert.True(reader.Read());

        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetBytes(2, -1, buffer, 0, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetBytes(2, 0, buffer, -1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetBytes(2, 0, buffer, 2, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetBytes(2, 0, buffer, 5, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetBytes(2, 0, buffer, 0, -1));
    }

    [Fact]
    public void GetCharsReadsString()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        var buffer = new char[4];
        Assert.True(reader.Read());

        Assert.Equal(9, reader.GetChars(1, 0, null, 0, 0));
        Assert.Equal(4, reader.GetChars(1, 0, buffer, 0, 4));
        Assert.Equal("Empl", new string(buffer));
        Assert.Equal(2, reader.GetChars(1, 7, buffer, 1, 3));
        Assert.Equal("Ee1l", new string(buffer));
    }

    [Fact]
    public void StreamAndTextReaderReadAll()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        Assert.True(reader.Read());

        using var stream = reader.GetStream(2);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        using var text = reader.GetTextReader(1);

        Assert.Equal("01020304", Convert.ToHexString(memory.ToArray()));
        Assert.Equal("Employee1", text.ReadToEnd());
    }

    private static void AssertOutOfRange(DbDataReader reader, int ordinal)
    {
        Func<object?>[] actions =
        [
            () => reader.IsDBNull(ordinal),
            () => reader.GetValue(ordinal),
            () => reader.GetInt64(ordinal),
            () => reader.GetString(ordinal),
            () => reader.GetBytes(ordinal, 0, new byte[2], 0, 2),
            () => reader.GetChars(ordinal, 0, new char[2], 0, 2),
            () => reader.GetFieldValue<long>(ordinal),
            () => reader[ordinal],
            () => reader.GetName(ordinal),
            () => reader.GetFieldType(ordinal),
            () => reader.GetDataTypeName(ordinal)
        ];

        Assert.All(actions, static x => Assert.True(Record.Exception(x) is IndexOutOfRangeException or ArgumentOutOfRangeException));
    }

    private static void AssertNoResult(DbDataReader reader)
    {
        Func<object?>[] actions =
        [
            () => reader.GetName(0),
            () => reader.GetOrdinal("Id"),
            () => reader.GetFieldType(0),
            () => reader.GetDataTypeName(0)
        ];

        Assert.All(actions, static x => Assert.Throws<InvalidOperationException>(x));
    }

    private static void AssertNoRow(DbDataReader reader)
    {
        Assert.Throws<InvalidOperationException>(() => reader.IsDBNull(0));
        Assert.Throws<InvalidOperationException>(() => reader.GetValue(0));
        Assert.Throws<InvalidOperationException>(() => reader.GetValues(new object[2]));
        Assert.Throws<InvalidOperationException>(() => reader.GetBytes(0, 0, new byte[2], 0, 2));
        Assert.Throws<InvalidOperationException>(() => reader.GetChars(0, 0, new char[2], 0, 2));
        Assert.Throws<InvalidOperationException>(() => reader.GetInt64(0));
        Assert.Throws<InvalidOperationException>(() => reader.GetString(1));
        Assert.Throws<InvalidOperationException>(() => reader.GetFieldValue<long>(0));
        Assert.Throws<InvalidOperationException>(() => reader[0]);
        Assert.Throws<InvalidOperationException>(() => reader["Id"]);
    }
}

public sealed class SqliteDataReaderContractTests() : DataReaderContractTests(new SqliteProvider());

public sealed class MockDataReaderContractTests() : DataReaderContractTests(new MockProvider());

public sealed class MockRepeatDataReaderContractTests() : DataReaderContractTests(new MockRepeatProvider());
