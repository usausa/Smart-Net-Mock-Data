namespace Smart.Mock.Contracts;

using System.Data;
using System.Data.Common;

public abstract class ParameterContractTests(IContractProvider provider)
{
    [Fact]
    public void DefaultIsInputOfString()
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        var parameter = cmd.CreateParameter();

        Assert.Equal(ParameterDirection.Input, parameter.Direction);
        Assert.Equal(DbType.String, parameter.DbType);
        Assert.Equal(string.Empty, parameter.ParameterName);
        Assert.Equal(string.Empty, parameter.SourceColumn);
    }

    [Fact]
    public void NullNameBecomesEmpty()
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        var parameter = cmd.CreateParameter();
        parameter.ParameterName = "Id";
        parameter.SourceColumn = "Id";

        parameter.ParameterName = null;
        parameter.SourceColumn = null;

        Assert.Equal(string.Empty, parameter.ParameterName);
        Assert.Equal(string.Empty, parameter.SourceColumn);
    }

    public static TheoryData<DbType> InferredDbTypes => new(Values.Keys);

    private static readonly Dictionary<DbType, object?[]> Values = new()
    {
        [DbType.String] = ["1", '1', new[] { '1' }, DBNull.Value, null],
        [DbType.Boolean] = [true],
        [DbType.Byte] = [(byte)1],
        [DbType.Int16] = [(short)1],
        [DbType.Int32] = [1, DayOfWeek.Monday],
        [DbType.Int64] = [1L],
        [DbType.Single] = [1.5f],
        [DbType.Double] = [1.5d],
        [DbType.Decimal] = [1.5m],
        [DbType.Guid] = [Guid.Empty],
        [DbType.Binary] = [new byte[] { 1 }],
        [DbType.DateTime] = [DateTime.UnixEpoch],
        [DbType.DateTimeOffset] = [DateTimeOffset.UnixEpoch],
        [DbType.Date] = [DateOnly.MinValue],
        [DbType.Time] = [TimeOnly.MinValue, TimeSpan.Zero],
        [DbType.Object] = [new object()]
    };

    [Theory]
    [MemberData(nameof(InferredDbTypes))]
    public void DbTypeIsInferredFromCurrentValue(DbType dbType)
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        var parameter = cmd.CreateParameter();

        foreach (var value in Values[dbType])
        {
            parameter.Value = 1;
            Assert.Equal(DbType.Int32, parameter.DbType);
            parameter.Value = value;
            Assert.Equal(dbType, parameter.DbType);
        }
    }

    [Fact]
    public void SpecifiedDbTypeIsKeptUntilReset()
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        var parameter = cmd.CreateParameter();
        parameter.DbType = DbType.AnsiString;

        parameter.Value = 1;
        Assert.Equal(DbType.AnsiString, parameter.DbType);

        parameter.ResetDbType();
        Assert.Equal(DbType.Int32, parameter.DbType);
    }

    [Fact]
    public void ParameterNameIsSearchedExactlyFirst()
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        AddParameter(cmd, "name");
        AddParameter(cmd, "NAME");

        Assert.Equal(0, cmd.Parameters.IndexOf("name"));
        Assert.Equal(1, cmd.Parameters.IndexOf("NAME"));
        Assert.Equal(0, cmd.Parameters.IndexOf("Name"));
        Assert.Equal(-1, cmd.Parameters.IndexOf("none"));
        Assert.Same(cmd.Parameters[1], cmd.Parameters["NAME"]);
    }

    [Fact]
    public void UnknownParameterNameThrows()
    {
        using var cmd = provider.CreateNonQueryCommand(null);
        AddParameter(cmd, "name");

        Assert.Contains("'none'", Assert.Throws<IndexOutOfRangeException>(() => cmd.Parameters["none"]).Message, StringComparison.Ordinal);
        Assert.Throws<IndexOutOfRangeException>(() => cmd.Parameters["none"] = cmd.CreateParameter());
        Assert.Throws<IndexOutOfRangeException>(() => cmd.Parameters.RemoveAt("none"));
        Assert.Single(cmd.Parameters);
    }

    private static void AddParameter(DbCommand cmd, string name)
    {
        var parameter = cmd.CreateParameter();
        parameter.ParameterName = name;
        cmd.Parameters.Add(parameter);
    }
}

public sealed class SqlClientParameterContractTests() : ParameterContractTests(new SqlClientProvider());

public sealed class MockParameterContractTests() : ParameterContractTests(new MockProvider());

public sealed class MockRepeatParameterContractTests() : ParameterContractTests(new MockRepeatProvider());
