using System.Text;

namespace IniFileHandler.Services;

public static class CsvExporter
{
    public static readonly string[] Header = ["Section", "Key", "Value"];

    /// <summary>
    /// Builds CSV text (RFC 4180 : a header row, then a row per entry, fields quoted where they contain a comma,
    /// a quote or a line break, and quotes doubled) with each record ended by <paramref name="newLine"/>.
    /// </summary>
    public static string ToCsv(IEnumerable<IniEntry> entries, string? newLine = null)
    {
        newLine ??= Environment.NewLine;

        var csv = new StringBuilder();

        csv.Append(string.Join(',', Header)).Append(newLine);

        foreach (var entry in entries)
        {
            csv.Append(Escape(entry.Section))
                .Append(',')
                .Append(Escape(entry.Key))
                .Append(',')
                .Append(Escape(entry.Value))
                .Append(newLine)
                ;
        }

        return csv.ToString();
    }

    private static string Escape(string field)
    {
        return field.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{field.Replace("\"", "\"\"")}\""
            : field;
    }
}
