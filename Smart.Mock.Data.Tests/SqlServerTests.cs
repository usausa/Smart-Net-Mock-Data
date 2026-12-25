namespace Smart.Mock;

using Microsoft.SqlServer.TransactSql.ScriptDom;

using Smart.Data.Mapper;
using Smart.Mock.Data;
using Smart.Mock.Data.SqlServer;

public sealed class SqlServerTests
{
    [Fact]
    public void ValidSqlExecute()
    {
        using var connection = new MockDbConnection();
        connection.SetupCommand(static cmd => cmd.SetupResult(0));

        connection.Execute("UPDATE Employee SET Name = @Name WHERE Id = @Id", new { Id = 1, Name = "Employee1" });

        var result = connection.ValidateSql();
        Assert.True(result.Valid, result.ToString());
    }

    [Fact]
    public void InvalidSqlExecute()
    {
        using var connection = new MockDbConnection();
        connection.SetupCommand(static cmd => cmd.SetupResult(0));

        connection.Execute("UPDATE Employee Name = @Name WHERE Id = @Id", new { Id = 1, Name = "Employee1" });

        var result = connection.ValidateSql();
        Assert.False(result.Valid, result.ToString());
    }

    [Fact]
    public void BatchIsValidated()
    {
        using var connection = new MockDbConnection();
        connection.SetupBatch(static batch => batch.SetupResult(0));
        connection.Open();
        using var batch = (MockDbBatch)connection.CreateBatch();
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE Employee SET Name = @Name" });
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "UPDATE Employee Name = @Name" });

        batch.ExecuteNonQuery();

        Assert.Equal(["UPDATE Employee Name = @Name"], batch.ValidateSql().Errors.Select(static x => x.CommandText));
        Assert.Equal(["UPDATE Employee Name = @Name"], connection.ValidateSql().Errors.Select(static x => x.CommandText));
    }

    [Fact]
    public void DataSourceIsValidated()
    {
        using var dataSource = new MockDbDataSource();
        dataSource.SetupConnection(static connection => connection.SetupCommand(static cmd => cmd.SetupResult(0)));
        dataSource.SetupConnection(static connection => connection.SetupCommand(static cmd => cmd.SetupResult(0)));

        using (var command = dataSource.CreateCommand("UPDATE Employee Name = @Name"))
        {
            command.ExecuteNonQuery();
        }

        using (var command = dataSource.CreateCommand("DELETE Employee WHER Id = @Id"))
        {
            command.ExecuteNonQuery();
        }

        Assert.Equal(["UPDATE Employee Name = @Name", "DELETE Employee WHER Id = @Id"], dataSource.ValidateSql().Errors.Select(static x => x.CommandText));
    }

    [Fact]
    public void ErrorsAreShownForEachSql()
    {
        using var connection = new MockDbConnection();
        connection.SetupCommand(static cmd => cmd.SetupResult(0));
        connection.SetupCommand(static cmd => cmd.SetupResult(0));
        connection.SetupCommand(static cmd => cmd.SetupResult(0));

        connection.Execute("SELECT 1; SELEC 2; SELEC 3");
        connection.Execute("SELECT 1");
        connection.Execute("SELECT *\r\nFORM Employee");

        var lines = connection.ValidateSql().ToString().Split("\r\n");

        Assert.Equal(7, lines.Length);
        Assert.Equal("Sql : 'SELECT 1; SELEC 2; SELEC 3'", lines[0]);
        Assert.StartsWith("Error [46010] (Line = 1, Column = 11) : '", lines[1], StringComparison.Ordinal);
        Assert.StartsWith("Error [46010] (Line = 1, Column = 20) : '", lines[2], StringComparison.Ordinal);
        Assert.Equal("Sql : 'SELECT *", lines[3]);
        Assert.Equal("FORM Employee'", lines[4]);
        Assert.StartsWith("Error [46005] (Line = 2, Column = 1) : '", lines[5], StringComparison.Ordinal);
    }

    [Fact]
    public void SqlIsParsedByGivenParser()
    {
        using var dataSource = new MockDbDataSource();
        dataSource.SetupConnection(static connection =>
        {
            connection.SetupCommand(static cmd => cmd.SetupResult(0));
            connection.SetupBatch(static batch => batch.SetupResult(0));
        });
        using var connection = (MockDbConnection)dataSource.OpenConnection();
        using var command = (MockDbCommand)connection.CreateCommand();
        command.CommandText = "SELECT * FROM Employee ORDER BY Id OFFSET 10 ROWS";
        command.ExecuteNonQuery();
        using var batch = (MockDbBatch)connection.CreateBatch();
        batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "SELECT * FROM Employee ORDER BY Id OFFSET 10 ROWS" });
        batch.ExecuteNonQuery();
        var parser = new TSql100Parser(true);

        Assert.True(dataSource.ValidateSql().Valid);
        Assert.False(command.ValidateSql(parser).Valid);
        Assert.False(batch.ValidateSql(parser).Valid);
        Assert.Equal(2, connection.ValidateSql(parser).Errors.Count);
        Assert.Equal(2, dataSource.ValidateSql(parser).Errors.Count);
    }
}
