namespace Smart.Mock.Contracts;

using System.Data.Common;

public interface IContractProvider
{
    DbConnection CreateConnection();

    DbCommand CreateNonQueryCommand(DbConnection? connection);

    DbCommand CreateScalarCommand(DbConnection? connection);

    DbCommand CreateReaderCommand(DbConnection? connection);
}
