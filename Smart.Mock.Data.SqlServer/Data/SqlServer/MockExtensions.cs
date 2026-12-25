namespace Smart.Mock.Data.SqlServer;

using Microsoft.SqlServer.TransactSql.ScriptDom;

public static class MockExtensions
{
    public static ValidateResult ValidateSql(this MockDbCommand command)
    {
        return command.ValidateSql(DefaultParser.Create());
    }

    public static ValidateResult ValidateSql(this MockDbCommand command, TSqlParser parser)
    {
        var result = new ValidateResult();
        Validate(result, command, parser);
        return result;
    }

    public static ValidateResult ValidateSql(this MockDbBatch batch)
    {
        return batch.ValidateSql(DefaultParser.Create());
    }

    public static ValidateResult ValidateSql(this MockDbBatch batch, TSqlParser parser)
    {
        var result = new ValidateResult();
        Validate(result, batch, parser);
        return result;
    }

    public static ValidateResult ValidateSql(this MockDbConnection connection)
    {
        return connection.ValidateSql(DefaultParser.Create());
    }

    public static ValidateResult ValidateSql(this MockDbConnection connection, TSqlParser parser)
    {
        var result = new ValidateResult();
        Validate(result, connection, parser);
        return result;
    }

    public static ValidateResult ValidateSql(this MockDbDataSource dataSource)
    {
        return dataSource.ValidateSql(DefaultParser.Create());
    }

    public static ValidateResult ValidateSql(this MockDbDataSource dataSource, TSqlParser parser)
    {
        var result = new ValidateResult();
        foreach (var connection in dataSource.Connections)
        {
            Validate(result, connection, parser);
        }

        return result;
    }

    private static void Validate(ValidateResult result, MockDbConnection connection, TSqlParser parser)
    {
        foreach (var command in connection.Commands)
        {
            Validate(result, command, parser);
        }

        foreach (var batch in connection.Batches)
        {
            Validate(result, batch, parser);
        }
    }

    private static void Validate(ValidateResult result, MockDbCommand command, TSqlParser parser)
    {
        foreach (var executedCommand in command.ExecutedCommands)
        {
            Validate(result, executedCommand.CommandText, parser);
        }
    }

    private static void Validate(ValidateResult result, MockDbBatch batch, TSqlParser parser)
    {
        foreach (var executedCommand in batch.ExecutedBatchCommands)
        {
            Validate(result, executedCommand.CommandText, parser);
        }
    }

    private static void Validate(ValidateResult result, string commandText, TSqlParser parser)
    {
        using var reader = new StringReader(commandText);
        parser.Parse(reader, out var errors);
        if (errors is not null)
        {
            result.AddErrors(commandText, errors);
        }
    }
}
