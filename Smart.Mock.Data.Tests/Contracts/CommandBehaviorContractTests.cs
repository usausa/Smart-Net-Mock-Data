namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;

public abstract class CommandBehaviorContractTests(IContractProvider provider)
{
    [Fact]
    public void SingleRowReturnsFirstRow()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SingleRow);

        Assert.True(reader.HasRows);
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt64(0));
        Assert.False(reader.Read());
        Assert.Throws<InvalidOperationException>(() => reader.GetInt64(0));
        Assert.False(reader.NextResult());
        Assert.Equal(0, reader.FieldCount);
    }

    [Fact]
    public void SingleResultReturnsFirstResult()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SingleResult);

        Assert.True(reader.Read());
        Assert.True(reader.Read());
        Assert.False(reader.Read());
        Assert.False(reader.NextResult());
        Assert.False(reader.NextResult());
        Assert.Equal(0, reader.FieldCount);
    }

    [Fact]
    public void SchemaOnlyReturnsNoRows()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SchemaOnly);

        Assert.False(reader.HasRows);
        Assert.False(reader.Read());
        Assert.Equal(4, reader.FieldCount);
        Assert.Equal("Id", reader.GetName(0));
        Assert.True(reader.NextResult());
        Assert.False(reader.HasRows);
        Assert.False(reader.Read());
        Assert.Equal("Total", reader.GetName(0));
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void SequentialAccessReadsForward()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SequentialAccess);
        var bytes = new byte[2];
        var chars = new char[2];

        Assert.True(reader.Read());
        Assert.False(reader.IsDBNull(0));
        Assert.Equal(1, reader.GetInt64(0));
        Assert.False(reader.IsDBNull(0));
        Assert.False(reader.IsDBNull(1));
        Assert.Equal(9, reader.GetChars(1, 0, null, 0, 0));
        Assert.Equal(2, reader.GetChars(1, 0, chars, 0, 2));
        Assert.Equal(2, reader.GetChars(1, 5, chars, 0, 2));
        Assert.Equal(4, reader.GetBytes(2, 0, null, 0, 2));
        Assert.Equal(2, reader.GetBytes(2, 0, bytes, 0, 2));
        Assert.False(reader.IsDBNull(2));
        Assert.Equal(2, reader.GetBytes(2, 2, bytes, 0, 2));
        Assert.Equal(0, reader.GetBytes(2, 4, bytes, 0, 2));
        Assert.Equal("EMPLOYEE1", reader.GetString(3));
        Assert.Equal("Id", reader.GetName(0));
        Assert.Equal(0, reader.GetOrdinal("Id"));

        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetInt64(0));
        Assert.True(reader.IsDBNull(1));
        Assert.Equal(DBNull.Value, reader.GetValue(1));
        Assert.Equal(DBNull.Value, reader.GetValue(2));
        Assert.Equal(DBNull.Value, reader.GetValue(2));
        Assert.False(reader.IsDBNull(3));
        Assert.Equal("EMPLOYEE2", reader["NAME"]);

        Assert.True(reader.NextResult());
        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetInt64(0));
    }

    [Fact]
    public void SequentialAccessContinuesAfterGetValues()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SequentialAccess);
        Assert.True(reader.Read());

        Assert.Equal(2, reader.GetValues(new object[2]));

        Assert.False(reader.IsDBNull(1));
        Assert.Equal(4, reader.GetBytes(2, 0, null, 0, 0));
        Assert.Throws<InvalidOperationException>(() => reader.GetValue(1));
    }

    [Fact]
    public void SequentialAccessReadsAgainAfterCopyFails()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SequentialAccess);
        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetChars(1, 0, new char[2], 0, 2));

        Assert.ThrowsAny<Exception>(() => reader.GetBytes(2, 0, new byte[1], 0, 2));
        Assert.Equal(2, reader.GetBytes(2, 0, new byte[2], 0, 2));

        Assert.ThrowsAny<Exception>(() => reader.GetBytes(2, 2, new byte[1], 0, 2));
        Assert.Equal(2, reader.GetBytes(2, 2, new byte[2], 0, 2));
    }

    [Fact]
    public void SequentialAccessThrowsWhenNullColumnIsSkipped()
    {
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SequentialAccess);
        Assert.True(reader.Read());
        Assert.True(reader.Read());

        Assert.True(reader.IsDBNull(2));

        Assert.Throws<InvalidOperationException>(() => reader.GetValue(1));
    }

    public static TheoryData<string> PassedColumns => new(Passed.Keys);

    private static readonly Dictionary<string, (Func<DbDataReader, object?> Pass, Func<DbDataReader, object?> Read)> Passed = new()
    {
        ["GetValue"] = (static x => x.GetString(1), static x => x.GetValue(0)),
        ["GetInt64"] = (static x => x.GetString(1), static x => x.GetInt64(0)),
        ["GetFieldValue"] = (static x => x.GetString(1), static x => x.GetFieldValue<long>(0)),
        ["IndexerByOrdinal"] = (static x => x[1], static x => x[0]),
        ["IndexerByName"] = (static x => x["Name"], static x => x["Id"]),
        ["IsDBNull"] = (static x => x.GetString(1), static x => x.IsDBNull(0)),
        ["SameColumn"] = (static x => x.GetInt64(0), static x => x.GetInt64(0)),
        ["SameColumnByName"] = (static x => x["Id"], static x => x["Id"]),
        ["SameColumnAfterIsDBNull"] = (static x => (x.GetInt64(0), x.IsDBNull(0)), static x => x.GetInt64(0)),
        ["AfterIsDBNull"] = (static x => x.IsDBNull(1), static x => x.GetInt64(0)),
        ["IsDBNullAfterIsDBNull"] = (static x => x.IsDBNull(1), static x => x.IsDBNull(0)),
        ["AfterGetValues"] = (static x => x.GetValues(new object[4]), static x => x.GetValue(3)),
        ["AfterGetValuesOfShortArray"] = (static x => x.GetValues(new object[2]), static x => x.GetValue(1)),
        ["AfterInvalidCast"] = (static x => Assert.Throws<InvalidCastException>(() => x.GetGuid(1)), static x => x.GetString(1)),
        ["GetBytesOfPassedColumn"] = (static x => x.GetString(3), static x => x.GetBytes(2, 0, new byte[2], 0, 2)),
        ["GetBytesOfPassedOffset"] = (static x => x.GetBytes(2, 0, new byte[2], 0, 2), static x => x.GetBytes(2, 1, new byte[2], 0, 2)),
        ["GetBytesOfPassedOffsetOfSecondRead"] = (static x => (x.GetBytes(2, 0, new byte[2], 0, 2), x.GetBytes(2, 2, new byte[1], 0, 1)), static x => x.GetBytes(2, 2, new byte[2], 0, 2)),
        ["GetBytesOfPassedOffsetAfterIsDBNull"] = (static x => (x.GetBytes(2, 0, new byte[2], 0, 2), x.IsDBNull(2)), static x => x.GetBytes(2, 1, new byte[2], 0, 2)),
        ["GetBytesOfPartiallyReadColumnAfterIsDBNull"] = (static x => (x.GetBytes(2, 0, new byte[2], 0, 2), x.IsDBNull(3)), static x => x.GetBytes(2, 2, new byte[2], 0, 2)),
        ["GetBytesAfterGetValue"] = (static x => x.GetValue(2), static x => x.GetBytes(2, 0, new byte[2], 0, 2)),
        ["GetValueAfterGetBytes"] = (static x => x.GetBytes(2, 0, new byte[2], 0, 2), static x => x.GetValue(2)),
        ["GetValueAfterGetBytesLength"] = (static x => x.GetBytes(2, 0, null, 0, 0), static x => x.GetValue(2)),
        ["GetBytesLengthOfPassedColumn"] = (static x => x.GetString(3), static x => x.GetBytes(2, 0, null, 0, 0)),
        ["GetCharsOfPassedOffset"] = (static x => x.GetChars(1, 0, new char[2], 0, 2), static x => x.GetChars(1, 0, new char[2], 0, 2)),
        ["GetStringAfterGetChars"] = (static x => x.GetChars(1, 0, new char[2], 0, 2), static x => x.GetString(1)),
        ["GetCharsAfterGetString"] = (static x => x.GetString(1), static x => x.GetChars(1, 0, new char[2], 0, 2)),
        ["GetStringAfterGetTextReader"] = (static x => x.GetTextReader(1).ReadToEnd(), static x => x.GetString(1))
    };

    [Theory]
    [MemberData(nameof(PassedColumns))]
    public void SequentialAccessThrowsWhenColumnIsPassed(string name)
    {
        var (pass, read) = Passed[name];
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader(CommandBehavior.SequentialAccess);
        Assert.True(reader.Read());

        pass(reader);

        Assert.Throws<InvalidOperationException>(() => read(reader));
    }

    [Theory]
    [MemberData(nameof(PassedColumns))]
    public void PassedColumnCanBeReadByDefault(string name)
    {
        var (pass, read) = Passed[name];
        using var con = provider.CreateConnection();
        con.Open();
        using var cmd = provider.CreateReaderCommand(con);
        using var reader = cmd.ExecuteReader();
        Assert.True(reader.Read());

        pass(reader);
        read(reader);
    }
}

public sealed class MockCommandBehaviorContractTests() : CommandBehaviorContractTests(new MockProvider());

public sealed class MockRepeatCommandBehaviorContractTests() : CommandBehaviorContractTests(new MockRepeatProvider());
