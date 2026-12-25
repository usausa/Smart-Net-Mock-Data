namespace Smart.Mock.Data.SqlServer;

using System.Globalization;
using System.Text;

using Microsoft.SqlServer.TransactSql.ScriptDom;

public sealed class ValidateResult
{
    public bool Valid => Errors.Count == 0;

    public IList<ValidateError> Errors { get; } = [];

    public void AddErrors(string commandText, IEnumerable<ParseError> errors)
    {
        foreach (var error in errors)
        {
            Errors.Add(new ValidateError(commandText, error));
        }
    }

    public override string ToString()
    {
        var sb = new StringBuilder(Errors.Count * 128);
        var commandText = default(string);
        foreach (var error in Errors)
        {
            if (error.CommandText != commandText)
            {
                commandText = error.CommandText;
                sb.Append(CultureInfo.InvariantCulture, $"Sql : '{commandText}'\r\n");
            }

            sb.Append(CultureInfo.InvariantCulture, $"Error [{error.Error.Number}] (Line = {error.Error.Line}, Column = {error.Error.Column}) : '{error.Error.Message}'\r\n");
        }

        return sb.ToString();
    }
}
