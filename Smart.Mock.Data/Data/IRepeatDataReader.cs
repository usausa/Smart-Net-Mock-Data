namespace Smart.Mock.Data;

using System.Data;
using System.Data.Common;

public interface IRepeatDataReader
{
    DbDataReader CreateReader(DbConnection? connection, CommandBehavior behavior);
}
