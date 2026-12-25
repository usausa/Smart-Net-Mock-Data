namespace Smart.Mock.Contracts;

public abstract class CommandContractTests(IContractProvider provider)
{
    [Fact]
    public void ExecuteNonQueryOnClosedConnectionThrows()
    {
        using var con = provider.CreateConnection();
        using var cmd = provider.CreateNonQueryCommand(con);

        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
    }

    [Fact]
    public void ExecuteScalarOnClosedConnectionThrows()
    {
        using var con = provider.CreateConnection();
        using var cmd = provider.CreateScalarCommand(con);

        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
    }

    [Fact]
    public void ExecuteReaderOnClosedConnectionThrows()
    {
        using var con = provider.CreateConnection();
        using var cmd = provider.CreateReaderCommand(con);

        Assert.Throws<InvalidOperationException>(cmd.ExecuteReader);
    }

    [Fact]
    public async Task ExecuteAsyncOnClosedConnectionReturnsFaultedTask()
    {
        await using var con = provider.CreateConnection();
        await using var nonQuery = provider.CreateNonQueryCommand(con);
        await using var scalar = provider.CreateScalarCommand(con);
        await using var reader = provider.CreateReaderCommand(con);

        var nonQueryTask = nonQuery.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        var scalarTask = scalar.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        var readerTask = reader.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() => nonQueryTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => scalarTask);
        await Assert.ThrowsAsync<InvalidOperationException>(() => readerTask);
    }

    [Fact]
    public void ExecuteWithoutConnectionThrows()
    {
        using var nonQuery = provider.CreateNonQueryCommand(null);
        using var scalar = provider.CreateScalarCommand(null);
        using var reader = provider.CreateReaderCommand(null);

        Assert.Throws<InvalidOperationException>(() => nonQuery.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(scalar.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(reader.ExecuteReader);
    }
}

public sealed class SqliteCommandContractTests() : CommandContractTests(new SqliteProvider());

public sealed class SqlClientCommandContractTests() : CommandContractTests(new SqlClientProvider());

public sealed class MockCommandContractTests() : CommandContractTests(new MockProvider());

public sealed class MockRepeatCommandContractTests() : CommandContractTests(new MockRepeatProvider());
