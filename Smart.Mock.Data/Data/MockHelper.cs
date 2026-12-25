namespace Smart.Mock.Data;

using System.Reflection;

public static class MockHelper
{
    public static MockDataReader CreateReader<T>(IEnumerable<T> source)
    {
        var columns = CreateColumns<T>();
        var rows = source.ToRows(columns);
        return new MockDataReader(columns, rows!);
    }

    public static MockDataReader Append<T>(this MockDataReader reader, IEnumerable<T> source)
    {
        var columns = CreateColumns<T>();
        var rows = source.ToRows(columns);
        reader.Append(columns, rows!);
        return reader;
    }

    public static MockColumn[] CreateColumns<T>() => ColumnsCache<T>.Value;

    private static class ColumnsCache<T>
    {
        internal static readonly MockColumn[] Value =
            GetReadableProperties(typeof(T))
                .Select(static x => new MockColumn(x.PropertyType, x.Name))
                .ToArray();
    }

    private static class PropertiesCache<T>
    {
        internal static readonly Dictionary<string, PropertyInfo> Value =
            GetReadableProperties(typeof(T)).ToDictionary(static x => x.Name, static x => x, StringComparer.Ordinal);
    }

    private static IEnumerable<PropertyInfo> GetReadableProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(static x => x.CanRead && (x.GetIndexParameters().Length == 0))
            .DistinctBy(static x => x.Name);

    public static IEnumerable<object?[]> ToRows<T>(this IEnumerable<T> source, IEnumerable<MockColumn> columns)
    {
        var propertyMap = PropertiesCache<T>.Value;
        var props = columns.Select(x => propertyMap[x.Name]).ToArray();
        return Iterator(source, props);

        static IEnumerable<object?[]> Iterator(IEnumerable<T> source, PropertyInfo[] props)
        {
            foreach (var entity in source)
            {
                var row = new object?[props.Length];
                for (var i = 0; i < props.Length; i++)
                {
                    row[i] = props[i].GetValue(entity);
                }
                yield return row;
            }
        }
    }
}
