namespace Smart.Mock;

using System.Data;
using System.Data.Common;

using Smart.Data.Mapper;
using Smart.Mock.Contracts;
using Smart.Mock.Data;
using Smart.Mock.Models;

public sealed class RepeatTests
{
    [Fact]
    public void ExecuteNonQueryRepeat()
    {
        using var con = new MockRepeatDbConnection(1);
        var value = con.Execute("UPDATE Test SET NAME = 'UsaUsa' WHERE Id = 1234");
        Assert.Equal(1, value);

        value = con.Execute("UPDATE Test SET NAME = 'UsaUsa' WHERE Id = 1234");
        Assert.Equal(1, value);
    }

    [Fact]
    public void ExecuteReaderRepeat()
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

#pragma warning disable CA2000
        using var con = new MockRepeatDbConnection(new MockDataReader(columns, rows));
#pragma warning restore CA2000
        var list1 = con.Query<Employee>("SELECT COUNT(*) FROM Employee").ToList();
        Assert.Equal(3, list1.Count);

        var list2 = con.Query<Employee>("SELECT COUNT(*) FROM Employee").ToList();
        Assert.Equal(3, list2.Count);
    }

    [Fact]
    public void BehaviorIsAppliedToEachExecution()
    {
        using var result = MockReaders.Employees();
        using var con = new MockRepeatDbConnection(result);
        using var cmd = con.CreateCommand();

        con.Open();
        using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow | CommandBehavior.CloseConnection))
        {
            Assert.True(reader.Read());
            Assert.False(reader.Read());
            Assert.False(reader.NextResult());
        }

        Assert.Equal(ConnectionState.Closed, con.State);

        con.Open();
        using (var reader = cmd.ExecuteReader())
        {
            Assert.True(reader.Read());
            Assert.True(reader.Read());
            Assert.True(reader.NextResult());
        }

        Assert.Equal(ConnectionState.Open, con.State);
    }

    [Fact]
    public void ReadersOfConnectionsAreIndependent()
    {
        using var result = MockReaders.Employees();
        using var dataSource = new MockRepeatDbDataSource(result);
        using var con1 = dataSource.OpenConnection();
        using var con2 = dataSource.OpenConnection();
        using var cmd1 = con1.CreateCommand();
        using var cmd2 = con2.CreateCommand();
        using var reader1 = cmd1.ExecuteReader();
        Assert.True(reader1.Read());

        using (var reader2 = cmd2.ExecuteReader(CommandBehavior.SingleRow | CommandBehavior.CloseConnection))
        {
            Assert.True(reader2.Read());
            Assert.False(reader2.Read());
        }

        Assert.Equal(ConnectionState.Closed, con2.State);
        Assert.Equal(ConnectionState.Open, con1.State);
        Assert.Equal(1L, reader1.GetInt64(0));
        Assert.True(reader1.Read());
        Assert.Equal(2L, reader1.GetInt64(0));
        Assert.False(reader1.Read());
        Assert.True(reader1.NextResult());
    }

    [Fact]
    public void ReaderStartsFromFirstRowRegardlessOfGivenReader()
    {
        using var result = MockReaders.Employees();
        Assert.True(result.Read());
        Assert.True(result.NextResult());
        result.Close();
        using var con = new MockRepeatDbConnection(result);
        con.Open();
        using var cmd = con.CreateCommand();

        using var reader = cmd.ExecuteReader();

        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.True(result.IsClosed);
    }

    [Fact]
    public void ReaderAndTransactionAreNotTracked()
    {
        using var result = MockReaders.Employees();
        using var con = new MockRepeatDbConnection(result);
        con.StateChange += static (_, _) => Assert.Fail();
        con.Open();
        using var cmd = con.CreateCommand();

        using var reader1 = cmd.ExecuteReader();
        using var reader2 = cmd.ExecuteReader();
        using var tx = con.BeginTransaction();
        using var reader3 = cmd.ExecuteReader();
        tx.Commit();
        con.Close();

        Assert.True(reader1.Read());
        Assert.True(reader2.Read());
        Assert.True(reader3.Read());
    }

    [Fact]
    public void CustomReaderIsCreatedForEachExecution()
    {
        var source = new CustomDataReader();
        using var con = new MockRepeatDbConnection(source);
        con.Open();
        using var cmd = con.CreateCommand();

        using var reader1 = cmd.ExecuteReader();
        using var reader2 = cmd.ExecuteReader(CommandBehavior.SingleRow);

        Assert.NotSame(reader1, reader2);
        Assert.Equal([(con, CommandBehavior.Default), (con, CommandBehavior.SingleRow)], source.Executions);
    }

    private sealed class CustomDataReader : IRepeatDataReader
    {
        public List<(DbConnection? Connection, CommandBehavior Behavior)> Executions { get; } = [];

        public DbDataReader CreateReader(DbConnection? connection, CommandBehavior behavior)
        {
            Executions.Add((connection, behavior));
            return MockReaders.Employees();
        }
    }
}
