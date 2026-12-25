namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;
using System.Globalization;

using Smart.Mock.Data;

public abstract class TypedValueContractTests
{
    private static readonly Dictionary<Type, TypedValue> Values = new[]
    {
        TypedValue.Create(true, static x => x.GetBoolean(0)),
        TypedValue.Create((byte)1, static x => x.GetByte(0)),
        TypedValue.Create('1', static x => x.GetChar(0)),
        TypedValue.Create(new DateTime(2000, 12, 31, 1, 2, 3), static x => x.GetDateTime(0)),
        TypedValue.Create(1.5m, static x => x.GetDecimal(0)),
        TypedValue.Create(1.5d, static x => x.GetDouble(0)),
        TypedValue.Create(1.5f, static x => x.GetFloat(0)),
        TypedValue.Create(new Guid("00112233-4455-6677-8899-aabbccddeeff"), static x => x.GetGuid(0)),
        TypedValue.Create((short)1, static x => x.GetInt16(0)),
        TypedValue.Create(1, static x => x.GetInt32(0)),
        TypedValue.Create(1L, static x => x.GetInt64(0)),
        TypedValue.Create("1", static x => x.GetString(0))
    }.ToDictionary(static x => x.Type);

    public static TheoryData<Type> Types => new(Values.Keys);

    protected abstract DbDataReader CreateReader(Type type, object? value);

    [Theory]
    [MemberData(nameof(Types))]
    public void ReadsValueOfSameType(Type type)
    {
        var value = Values[type];
        using var reader = CreateReader(type, value.Value);
        Assert.True(reader.Read());

        Assert.Equal(value.Value, value.Get(reader));
        Assert.Equal(value.Value, value.GetFieldValue(reader));
        Assert.Equal(value.Value, reader.GetValue(0));
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void OtherTypeThrows(Type type)
    {
        using var reader = CreateReader(type, Values[type].Value);
        Assert.True(reader.Read());

        foreach (var other in Values.Values.Where(x => x.Type != type))
        {
            Assert.Throws<InvalidCastException>(() => other.Get(reader));
            Assert.Throws<InvalidCastException>(() => other.GetFieldValue(reader));
        }
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void NullThrows(Type type)
    {
        using var reader = CreateReader(type, null);
        Assert.True(reader.Read());

        Assert.True(reader.IsDBNull(0));
        Assert.Equal(DBNull.Value, reader.GetValue(0));
        Assert.Throws<InvalidCastException>(() => Values[type].Get(reader));
        Assert.Throws<InvalidCastException>(() => Values[type].GetFieldValue(reader));
    }

    [Fact]
    public void GetBytesOfNullOrOtherTypeThrows()
    {
        using var nullReader = CreateReader(typeof(byte[]), null);
        using var stringReader = CreateReader(typeof(string), "1");
        Assert.True(nullReader.Read());
        Assert.True(stringReader.Read());

        Assert.Throws<InvalidCastException>(() => nullReader.GetBytes(0, 0, new byte[1], 0, 1));
        Assert.Throws<InvalidCastException>(() => nullReader.GetBytes(0, 0, null, 0, 0));
        Assert.Throws<InvalidCastException>(() => stringReader.GetBytes(0, 0, new byte[1], 0, 1));
        Assert.Throws<InvalidCastException>(() => stringReader.GetBytes(0, 0, null, 0, 0));
    }

    [Fact]
    public void GetCharsOfNullOrOtherTypeThrows()
    {
        using var nullReader = CreateReader(typeof(string), null);
        using var intReader = CreateReader(typeof(int), 1);
        Assert.True(nullReader.Read());
        Assert.True(intReader.Read());

        Assert.Throws<InvalidCastException>(() => nullReader.GetChars(0, 0, new char[1], 0, 1));
        Assert.Throws<InvalidCastException>(() => nullReader.GetChars(0, 0, null, 0, 0));
        Assert.Throws<InvalidCastException>(() => intReader.GetChars(0, 0, new char[1], 0, 1));
        Assert.Throws<InvalidCastException>(() => intReader.GetChars(0, 0, null, 0, 0));
    }

    private sealed record TypedValue(Type Type, object Value, Func<DbDataReader, object> Get, Func<DbDataReader, object> GetFieldValue)
    {
        public static TypedValue Create<T>(T value, Func<DbDataReader, T> get)
            where T : notnull =>
            new(typeof(T), value, x => get(x), static x => x.GetFieldValue<T>(0));
    }
}

public sealed class DataTableReaderTypedValueContractTests : TypedValueContractTests
{
    protected override DbDataReader CreateReader(Type type, object? value)
    {
        using var table = new DataTable();
        table.Locale = CultureInfo.InvariantCulture;
        table.Columns.Add("Value", type);
        table.Rows.Add(value ?? DBNull.Value);
        return table.CreateDataReader();
    }
}

public sealed class MockTypedValueContractTests : TypedValueContractTests
{
    protected override DbDataReader CreateReader(Type type, object? value) =>
        new MockDataReader([new MockColumn(type, "Value")], [[value!]]);
}
