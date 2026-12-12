using System.Text;

namespace ConsoleApplications.Common.Services;

/// <summary>Writes CSV as per RFC 4180 - fields are quoted where they contain a comma, a quote or a line break, and quotes are doubled.</summary>
public static class Csv
{
    /// <summary>A single field, quoted if it needs to be.</summary>
    public static string Field(string? value)
    {
        value ??= string.Empty;

        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }

    /// <summary>A single record (without a line ending).</summary>
    public static string Row(IEnumerable<string?> fields) => string.Join(',', fields.Select(Field));

    /// <summary>Records, each ended by <paramref name="newLine"/> (the platform's, if not given).</summary>
    public static string Rows(IEnumerable<IEnumerable<string?>> rows, string? newLine = null)
    {
        newLine ??= Environment.NewLine;

        var csv = new StringBuilder();

        foreach (var row in rows)
            csv.Append(Row(row)).Append(newLine);

        return csv.ToString();
    }
}
