namespace Smart.Mock;

using System.Data;

using Smart.Mock.Data;

public sealed class ParameterTests
{
    [Theory]
    [InlineData((sbyte)1, DbType.SByte)]
    [InlineData((ushort)1, DbType.UInt16)]
    [InlineData(1u, DbType.UInt32)]
    [InlineData(1ul, DbType.UInt64)]
    public void DbTypeIsInferredFromValueOfOtherIntegers(object value, DbType dbType)
    {
        var parameter = new MockDbParameter { Value = value };

        Assert.Equal(dbType, parameter.DbType);
    }
}
