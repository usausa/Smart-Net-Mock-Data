namespace Smart.Mock.Data.SqlServer;

using Microsoft.SqlServer.TransactSql.ScriptDom;

public sealed class ValidateError
{
    public string CommandText { get; }

    public ParseError Error { get; }

    public ValidateError(string commandText, ParseError error)
    {
        CommandText = commandText;
        Error = error;
    }
}
