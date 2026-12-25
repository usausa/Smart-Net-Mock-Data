namespace Smart.Mock;

using System.Data;

using Smart.Mock.Data;

public sealed class ExecutedCommandTests
{
    [Fact]
    public void RecordKeepsParametersAtExecution()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        var parameter = new MockDbParameter { ParameterName = "Id" };
        cmd.Parameters.Add(parameter);

        for (var i = 1; i <= 3; i++)
        {
            parameter.Value = i;
            cmd.SetupResult(1);
            cmd.ExecuteNonQuery();
        }

        cmd.Parameters.Clear();

        Assert.Equal([1, 2, 3], cmd.ExecutedCommands.Select(static x => x.Parameters["Id"].Value));
    }

    [Fact]
    public void RecordKeepsAllPropertiesOfParameter()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.Parameters.Add(new MockDbParameter
        {
            ParameterName = "Id",
            DbType = DbType.AnsiString,
            Direction = ParameterDirection.InputOutput,
            IsNullable = true,
            Size = 8,
            SourceColumn = "Source",
            SourceColumnNullMapping = true,
            Value = 1
        });
        cmd.Parameters.Add(new MockDbParameter { ParameterName = "Code", Value = 1L });
        cmd.SetupResult(1);

        cmd.ExecuteNonQuery();

        var parameters = cmd.ExecutedCommands[0].Parameters;
        Assert.Equal(2, parameters.Count);
        Assert.NotSame(cmd.Parameters[0], parameters[0]);
        Assert.Equivalent(cmd.Parameters[0], parameters[0], true);
        Assert.Equivalent(cmd.Parameters[1], parameters[1], true);
        parameters[1].Value = "A";
        Assert.Equal(DbType.String, parameters[1].DbType);
    }

    [Fact]
    public void RecordWithoutParameterIsEmpty()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.SetupResult(1);

        cmd.ExecuteNonQuery();
        cmd.Parameters.Add(new MockDbParameter { ParameterName = "Id" });

        Assert.Empty(cmd.ExecutedCommands[0].Parameters);
    }

    [Fact]
    public void RecordKeepsArrayContentAtExecution()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        var buffer = new byte[2];
        cmd.Parameters.Add(new MockDbParameter { ParameterName = "Data", Value = buffer });

        for (var i = 1; i <= 2; i++)
        {
            buffer.AsSpan().Fill((byte)i);
            cmd.SetupResult(1);
            cmd.ExecuteNonQuery();
        }

        Assert.Equal([new byte[] { 1, 1 }, new byte[] { 2, 2 }], cmd.ExecutedCommands.Select(static x => x.Parameters["Data"].Value));
    }

    [Fact]
    public void OutputValuesAreReturnedToParameters()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        foreach (var direction in Enum.GetValues<ParameterDirection>())
        {
            cmd.Parameters.Add(new MockDbParameter { ParameterName = direction.ToString(), Direction = direction, Value = 1 });
        }

        cmd.Executing = static x =>
        {
            foreach (MockDbParameter parameter in x.Parameters)
            {
                Assert.Equal(1, parameter.Value);
                parameter.Value = 2;
            }
        };
        cmd.SetupResult(0);
        cmd.ExecuteNonQuery();

        Assert.Equal(1, cmd.Parameters[nameof(ParameterDirection.Input)].Value);
        Assert.Equal(2, cmd.Parameters[nameof(ParameterDirection.Output)].Value);
        Assert.Equal(2, cmd.Parameters[nameof(ParameterDirection.InputOutput)].Value);
        Assert.Equal(2, cmd.Parameters[nameof(ParameterDirection.ReturnValue)].Value);
    }

    [Fact]
    public void ValueWrittenToOriginalParameterIsKept()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        var parameter = new MockDbParameter { ParameterName = "Out", Direction = ParameterDirection.Output };
        cmd.Parameters.Add(parameter);
        cmd.Executing = _ => parameter.Value = 5;
        cmd.SetupResult(0);
        cmd.ExecuteNonQuery();

        Assert.Equal(5, parameter.Value);
    }

    [Fact]
    public void ParametersCanBeChangedInExecuting()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        var parameters = cmd.Parameters;

        cmd.Executing = x =>
        {
            x.Parameters.Add(new MockDbParameter { Direction = ParameterDirection.Output, Value = 1 });
            parameters.Add(new MockDbParameter { Direction = ParameterDirection.Output, Value = 2 });
        };
        cmd.SetupResult(0);
        cmd.ExecuteNonQuery();
        Assert.Equal(2, parameters[0].Value);

        cmd.Executing = static x => x.Parameters.Clear();
        cmd.SetupResult(0);
        cmd.ExecuteNonQuery();
        Assert.Equal(2, parameters[0].Value);

        cmd.Executing = _ => parameters.Clear();
        cmd.SetupResult(0);
        cmd.ExecuteNonQuery();
        Assert.Empty(parameters);
    }

    [Fact]
    public void RecordRemainsWhenExecutingThrows()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.Parameters.Add(new MockDbParameter { ParameterName = "Id", Direction = ParameterDirection.InputOutput, Value = 1 });
        cmd.Executing = static x =>
        {
            x.Parameters["Id"].Value = 2;
            throw new TimeoutException();
        };
        cmd.SetupResult(0);

        Assert.Throws<TimeoutException>(() => cmd.ExecuteNonQuery());

        Assert.Single(cmd.ExecutedCommands);
        Assert.Equal(1, cmd.Parameters["Id"].Value);
    }

    [Fact]
    public void ExecutingThrowsWithoutResult()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var cmd = new MockDbCommand();
        cmd.Connection = con;
        cmd.Executing = static _ => throw new TimeoutException();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        batch.Executing = static _ => throw new TimeoutException();

        Assert.Throws<TimeoutException>(() => cmd.ExecuteNonQuery());
        Assert.Throws<TimeoutException>(() => batch.ExecuteNonQuery());
        Assert.Single(cmd.ExecutedCommands);

        cmd.Executing = null;
        batch.Executing = null;
        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
    }

    [Fact]
    public void BatchRecordKeepsParametersAtExecution()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        var parameter = new MockDbParameter { ParameterName = "Id" };
        var command = new MockDbBatchCommand { CommandText = "UPDATE A SET X = 1" };
        command.Parameters.Add(parameter);
        batch.BatchCommands.Add(command);

        for (var i = 1; i <= 2; i++)
        {
            parameter.Value = i;
            batch.SetupResult(1);
            batch.ExecuteNonQuery();
        }

        Assert.Equal([1, 2], batch.ExecutedBatchCommands.Select(static x => x.Parameters["Id"].Value));
    }

    [Fact]
    public void BatchOutputValuesAreReturnedToParameters()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        for (var i = 1; i <= 2; i++)
        {
            var command = new MockDbBatchCommand { CommandText = "EXEC A" };
            command.Parameters.Add(new MockDbParameter { ParameterName = "In", Value = i });
            command.Parameters.Add(new MockDbParameter { ParameterName = "Out", Direction = ParameterDirection.Output, Value = i });
            batch.BatchCommands.Add(command);
        }

        batch.Executing = static commands =>
        {
            foreach (var x in commands)
            {
                x.Parameters["Out"].Value = (int)x.Parameters["In"].Value! * 10;
                x.Parameters["In"].Value = 0;
            }
        };
        batch.SetupResult(0);
        batch.ExecuteNonQuery();

        Assert.Equal([1, 10], batch.BatchCommands[0].Parameters.Cast<MockDbParameter>().Select(static x => x.Value));
        Assert.Equal([2, 20], batch.BatchCommands[1].Parameters.Cast<MockDbParameter>().Select(static x => x.Value));
    }

    [Fact]
    public void BatchValueWrittenToOriginalParameterIsKept()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        var parameter = new MockDbParameter { ParameterName = "Out", Direction = ParameterDirection.Output };
        var command = new MockDbBatchCommand { CommandText = "EXEC A" };
        command.Parameters.Add(parameter);
        batch.BatchCommands.Add(command);
        batch.Executing = _ => parameter.Value = 5;
        batch.SetupResult(0);
        batch.ExecuteNonQuery();

        Assert.Equal(5, parameter.Value);
    }

    [Fact]
    public void BatchCommandsCanBeChangedInExecuting()
    {
        using var con = new MockDbConnection();
        con.Open();
        using var batch = new MockDbBatch();
        batch.Connection = con;
        var commands = batch.BatchCommands;

        batch.Executing = _ => commands.Add(new MockDbBatchCommand());
        batch.SetupResult(0);
        batch.ExecuteNonQuery();
        Assert.Single(commands);

        batch.Executing = _ => commands.Clear();
        batch.SetupResult(0);
        batch.ExecuteNonQuery();
        Assert.Empty(commands);
    }
}
