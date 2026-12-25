namespace Smart.Mock;

using System.Reflection.Metadata;

using Smart.Mock.Data;

public sealed class MockHelperTests
{
    [Fact]
    public void ColumnTypeIsUnderlyingType()
    {
        var columns = MockHelper.CreateColumns<ValueEntity>().ToDictionary(static x => x.Name, static x => x.DataType);

        Assert.Equal(typeof(int), columns[nameof(ValueEntity.Id)]);
        Assert.Equal(typeof(int), columns[nameof(ValueEntity.Age)]);
        Assert.Equal(typeof(int), columns[nameof(ValueEntity.Day)]);
        Assert.Equal(typeof(int), columns[nameof(ValueEntity.Holiday)]);
        Assert.Equal(typeof(byte), columns[nameof(ValueEntity.Code)]);
        Assert.Equal(typeof(string), columns[nameof(ValueEntity.Name)]);
    }

    [Fact]
    public void ValueIsUnderlyingValue()
    {
        using var reader = MockHelper.CreateReader(
        [
            new ValueEntity { Id = 1, Age = 20, Day = DayOfWeek.Friday, Holiday = DayOfWeek.Sunday, Code = PrimitiveTypeCode.Int32, Name = "Employee1" },
            new ValueEntity { Id = 2 }
        ]);

        Assert.True(reader.Read());
        Assert.Equal(20, reader[nameof(ValueEntity.Age)]);
        Assert.Equal(5, reader[nameof(ValueEntity.Day)]);
        Assert.Equal(5, reader.GetInt32(reader.GetOrdinal(nameof(ValueEntity.Day))));
        Assert.Equal(0, reader[nameof(ValueEntity.Holiday)]);
        Assert.Equal((byte)PrimitiveTypeCode.Int32, reader[nameof(ValueEntity.Code)]);

        Assert.True(reader.Read());
        Assert.Equal(DBNull.Value, reader[nameof(ValueEntity.Age)]);
        Assert.Equal(DBNull.Value, reader[nameof(ValueEntity.Holiday)]);
        Assert.Equal(DBNull.Value, reader[nameof(ValueEntity.Name)]);
    }

    [Fact]
    public void StaticPropertyAndIndexerAreNotColumns()
    {
        using var reader = MockHelper.CreateReader([new MemberEntity { Id = 1 }]);

        Assert.Equal(1, reader.FieldCount);
        Assert.Equal(nameof(MemberEntity.Id), reader.GetName(0));
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt32(0));
    }

    [Fact]
    public void WriteOnlyPropertyIsNotColumn()
    {
        using var reader = MockHelper.CreateReader([new WriteOnlyEntity { Value = 1 }]);

        Assert.Equal(1, reader.FieldCount);
        Assert.Equal(nameof(WriteOnlyEntity.Id), reader.GetName(0));
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt32(0));
    }

    [Fact]
    public void HiddenPropertyIsReplacedByDerivedProperty()
    {
        using var reader = MockHelper.CreateReader([new DerivedEntity { Id = 1, Value = 2 }]);

        Assert.Equal(2, reader.FieldCount);
        Assert.Equal(typeof(int), reader.GetFieldType(reader.GetOrdinal(nameof(DerivedEntity.Value))));
        Assert.True(reader.Read());
        Assert.Equal(1, reader[nameof(DerivedEntity.Id)]);
        Assert.Equal(2, reader[nameof(DerivedEntity.Value)]);
    }

    public sealed class ValueEntity
    {
        public int Id { get; set; }

        public int? Age { get; set; }

        public DayOfWeek Day { get; set; }

        public DayOfWeek? Holiday { get; set; }

        public PrimitiveTypeCode? Code { get; set; }

        public string? Name { get; set; }
    }

    public sealed class MemberEntity
    {
        public static int Count { get; set; }

        public int Id { get; set; }

        public int this[int index] => Id + index;
    }

    private sealed class WriteOnlyEntity
    {
        public int Id { get; private set; }

        public int Value
        {
            set => Id = value;
        }
    }

    public class BaseEntity
    {
        public int Id { get; set; }

        public object? Value { get; set; }
    }

    public sealed class DerivedEntity : BaseEntity
    {
        public new int Value { get; set; }
    }
}
