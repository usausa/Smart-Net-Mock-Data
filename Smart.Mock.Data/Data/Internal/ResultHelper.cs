namespace Smart.Mock.Data.Internal;

using System.Data.Common;

internal static class ResultHelper
{
    public static int ToRecordsAffected(object? result) =>
        result is int value ? value : throw CreateInvalidResultException(typeof(int), result);

    public static DbDataReader ToReader(object? result) =>
        result as DbDataReader ?? throw CreateInvalidResultException(typeof(DbDataReader), result);

    private static InvalidOperationException CreateInvalidResultException(Type type, object? result) =>
        new($"The setup result must be '{type}', but was '{result?.GetType().ToString() ?? "null"}'.");
}
