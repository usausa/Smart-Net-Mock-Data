namespace Smart.Mock.Data;

using System.Collections;
using System.Data;
using System.Data.Common;
using System.Runtime.InteropServices;

#pragma warning disable CA1010
public sealed class MockDbParameterCollection : DbParameterCollection
{
    private readonly List<MockDbParameter> parameters;

    public override object SyncRoot => ((ICollection)parameters).SyncRoot;

    public override int Count => parameters.Count;

    public MockDbParameterCollection()
        : this([])
    {
    }

    private MockDbParameterCollection(List<MockDbParameter> parameters)
    {
        this.parameters = parameters;
    }

    public override IEnumerator GetEnumerator() => parameters.GetEnumerator();

    protected override DbParameter GetParameter(int index) => parameters[index];

    protected override void SetParameter(int index, DbParameter value) => parameters[index] = (MockDbParameter)value;

    protected override void SetParameter(string parameterName, DbParameter value) => parameters[IndexOfChecked(parameterName)] = (MockDbParameter)value;

    protected override DbParameter GetParameter(string parameterName) => parameters[IndexOfChecked(parameterName)];

    public override int Add(object value)
    {
        parameters.Add((MockDbParameter)value);
        return parameters.Count - 1;
    }

    public override void AddRange(Array values) => parameters.AddRange(values.Cast<MockDbParameter>());

    public override void Clear() => parameters.Clear();

    public override bool Contains(object value) => parameters.Contains((MockDbParameter)value);

    public override bool Contains(string value) => IndexOf(value) != -1;

    public override void CopyTo(Array array, int index) => ((ICollection)parameters).CopyTo(array, index);

    public override int IndexOf(object value) => parameters.IndexOf((MockDbParameter)value);

    public override int IndexOf(string parameterName)
    {
        var index = -1;
        var span = CollectionsMarshal.AsSpan(parameters);
        for (var i = 0; i < span.Length; i++)
        {
            var name = span[i].ParameterName;
            if (String.Equals(name, parameterName, StringComparison.OrdinalIgnoreCase))
            {
                if (name == parameterName)
                {
                    return i;
                }

                if (index < 0)
                {
                    index = i;
                }
            }
        }

        return index;
    }

    public override void Insert(int index, object value) => parameters.Insert(index, (MockDbParameter)value);

    public override void Remove(object value) => parameters.Remove((MockDbParameter)value);

    public override void RemoveAt(int index) => parameters.RemoveAt(index);

    public override void RemoveAt(string parameterName) => parameters.RemoveAt(IndexOfChecked(parameterName));

    private int IndexOfChecked(string parameterName)
    {
        var index = IndexOf(parameterName);
        if (index == -1)
        {
#pragma warning disable CA2201
            throw new IndexOutOfRangeException($"Parameter '{parameterName}' is not found.");
#pragma warning restore CA2201
        }

        return index;
    }

    internal MockDbParameterCollection Clone() => new(parameters.ConvertAll(static x => x.Clone()));

    internal object?[] GetValues()
    {
        var values = new object?[parameters.Count];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = parameters[i].Value;
        }

        return values;
    }

    internal void SetOutputValues(MockDbParameterCollection source, object?[] previousValues)
    {
        var count = Math.Min(previousValues.Length, Math.Min(parameters.Count, source.Count));
        for (var i = 0; i < count; i++)
        {
            if ((parameters[i].Direction != ParameterDirection.Input) && (parameters[i].Value == previousValues[i]))
            {
                parameters[i].Value = source.parameters[i].Value;
            }
        }
    }
}
#pragma warning restore CA1010
