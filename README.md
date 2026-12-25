# Smart.Mock.Data .NET - mock data library for .NET

| Package | Info |
|:-|:-|
| Usa.Smart.Mock.Data | [![NuGet](https://img.shields.io/nuget/v/Usa.Smart.Mock.Data.svg)](https://www.nuget.org/packages/Usa.Smart.Mock.Data) |
| Usa.Smart.Mock.Data.SqlServer | [![NuGet](https://img.shields.io/nuget/v/Usa.Smart.Mock.Data.SqlServer.svg)](https://www.nuget.org/packages/Usa.Smart.Mock.Data.SqlServer) |

## What is this?

* ADO.NET mock library
* Returns the prepared results and records the executed SQL, without a database

### Usage example

The examples use the extension methods of [Usa.Smart.Data.Mapper](https://github.com/usausa/Smart-Net-Data-Mapper). Call `SetupCommand` for each command, and `SetupResult` for each execution.

```csharp
// ExecuteNonQuery
await using (var con = new MockDbConnection())
{
    con.SetupCommand(cmd => cmd.SetupResult(1));

    var value = await con.ExecuteAsync("UPDATE Test SET NAME = 'UsaUsa' WHERE Id = 1234");

    Assert.Equal(1, value);
}
```

```csharp
// ExecuteScalar
await using (var con = new MockDbConnection())
{
    con.SetupCommand(cmd => cmd.SetupResult(1));

    var value = await con.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Test");

    Assert.Equal(1, value);
}
```

```csharp
// ExecuteReader
await using (var con = new MockDbConnection())
{
    var columns = new[]
    {
        new MockColumn(typeof(int), "Id"),
        new MockColumn(typeof(string), "Name")
    };
    var rows = new List<object[]>
    {
        new object[] { 1, "Employee1" },
        new object[] { 2, "Employee2" },
        new object[] { 3, "Employee3" }
    };
    con.SetupCommand(cmd => cmd.SetupResult(new MockDataReader(columns, rows)));

    var list = await con.QueryListAsync<Employee>("SELECT Id, Name FROM Employee");

    Assert.Equal(3, list.Count);
}
```

```csharp
// ExecuteReader from typed source
await using (var con = new MockDbConnection())
{
    var entities = new List<Employee>
    {
        new() { Id = 1, Name = "Employee1" },
        new() { Id = 2, Name = "Employee2" },
        new() { Id = 3, Name = "Employee3" }
    };
    con.SetupCommand(cmd => cmd.SetupResult(MockHelper.CreateReader(entities)));

    var list = await con.QueryListAsync<Employee>("SELECT Id, Name FROM Employee");

    Assert.Equal(3, list.Count);
}
```

```csharp
// Executed SQL and parameters
await using (var con = new MockDbConnection())
{
    con.SetupCommand(cmd => cmd.SetupResult(1));

    await con.ExecuteAsync("DELETE FROM Employee WHERE Id = @Id", new { Id = 1 });

    var executed = con.Commands[0].ExecutedCommands[0];
    Assert.Equal("DELETE FROM Employee WHERE Id = @Id", executed.CommandText);
    Assert.Equal(1, executed.Parameters["Id"].Value);

    // SQL syntax validation (Usa.Smart.Mock.Data.SqlServer)
    Assert.True(con.ValidateSql().Valid);
}
```

```csharp
// Output parameter
con.SetupCommand(cmd =>
{
    cmd.Executing = x => x.Parameters["Total"].Value = 100;
    cmd.SetupResult(0);
});

// Exception
con.SetupCommand(cmd => cmd.Executing = _ => throw new TimeoutException());
```

```csharp
// DbBatch
await using (var con = new MockDbConnection())
{
    con.SetupBatch(x => x.SetupResult(2));
    await con.OpenAsync();

    await using var batch = con.CreateBatch();
    batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "DELETE FROM Employee WHERE Id = 1" });
    batch.BatchCommands.Add(new MockDbBatchCommand { CommandText = "DELETE FROM Employee WHERE Id = 2" });
    var value = await batch.ExecuteNonQueryAsync();

    Assert.Equal(2, value);
}
```

```csharp
// DbDataSource
await using (var dataSource = new MockDbDataSource())
{
    dataSource.SetupConnection(con => con.SetupCommand(cmd => cmd.SetupResult(1)));

    await using var command = dataSource.CreateCommand("DELETE FROM Employee WHERE Id = 1");
    var value = await command.ExecuteNonQueryAsync();

    Assert.Equal(1, value);
}
```

```csharp
// Same result for every execution (for benchmark)
await using (var con = new MockRepeatDbConnection(1))
{
    for (var i = 0; i < 10; i++)
    {
        await con.ExecuteAsync("DELETE FROM Employee WHERE Id = 1");
    }
}
```
