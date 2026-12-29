namespace MiniDataProfiler.Mocks;

using System.Data.Common;

using Microsoft.Data.Sqlite;

internal static class SampleParameters
{
    private static readonly (string Name, string Value)[] Expected =
    [
        ("@text", "v1"),
        ("@null", "NULL"),
        ("@dbnull", "NULL"),
        ("@bytes", "byte[3]"),
        ("@number", "1234.5"),
        ("@datetime", "2026-12-29T01:02:03.4560000Z"),
        ("@offset", "2026-12-29T01:02:03.4560000+09:00"),
        ("@date", "2026-12-29"),
        ("@time", "01:02:03.4560000"),
        ("@formattable", "1.5"),
        ("@object", "http://localhost/")
    ];

    public static string ExpectedText => String.Join(", ", Expected.Select(static x => $"{x.Name}={x.Value}"));

    public static string ExpectedMaskedText => String.Join(", ", Expected.Select(static x => $"{x.Name}={Mask(x.Name, x.Value)}"));

    public static IEnumerable<KeyValuePair<string, object?>> ExpectedTags =>
        Expected.Select(static x => KeyValuePair.Create("db.query.parameter." + x.Name, (object?)x.Value));

    public static IEnumerable<KeyValuePair<string, object?>> ExpectedMaskedTags =>
        Expected.Select(static x => KeyValuePair.Create("db.query.parameter." + x.Name, Mask(x.Name, x.Value)));

    public static void AddTo(DbCommand command)
    {
        var time = new TimeOnly(1, 2, 3, 456);
        var date = new DateOnly(2026, 12, 29);

        Add(command, "@text", "v1");
        Add(command, "@null", null);
        Add(command, "@dbnull", DBNull.Value);
        Add(command, "@bytes", new byte[] { 1, 2, 3 });
        Add(command, "@number", 1234.5m);
        Add(command, "@datetime", date.ToDateTime(time, DateTimeKind.Utc));
        Add(command, "@offset", new DateTimeOffset(date, time, TimeSpan.FromHours(9)));
        Add(command, "@date", date);
        Add(command, "@time", time);
        Add(command, "@formattable", (FormattableString)$"{1.5}");
        Add(command, "@object", new Uri("http://localhost/"));
    }

    private static void Add(DbCommand command, string name, object? value) =>
        command.Parameters.Add(new SqliteParameter { ParameterName = name, Value = value });

    public static object? MaskExceptText(DbParameter parameter) =>
        Mask(parameter.ParameterName, parameter.Value);

    private static object? Mask(string name, object? value) => name == "@text" ? value : "***";
}
