namespace Smart.Mock.Contracts;

using Smart.Mock.Data;

public static class MockReaders
{
    public static MockDataReader Employees()
    {
        var reader = new MockDataReader(
            [new MockColumn(typeof(long), "Id"), new MockColumn(typeof(string), "Name"), new MockColumn(typeof(byte[]), "Image"), new MockColumn(typeof(string), "NAME")],
            [[1L, "Employee1", new byte[] { 1, 2, 3, 4 }, "EMPLOYEE1"], [2L, null!, null!, "EMPLOYEE2"]]);
        reader.Append([new MockColumn(typeof(long), "Total"), new MockColumn(typeof(long), "Id")], [[2L, 1L]]);
        return reader;
    }
}
