using ConsoleApplications.Common.Services;

namespace IniFileHandler.Services;

public static class CsvExporter
{
    public static readonly string[] Header = ["Section", "Key", "Value"];

    /// <summary>
    /// Builds CSV text (RFC 4180 : a header row, then a row per entry) with each record ended by <paramref name="newLine"/>.
    /// </summary>
    public static string ToCsv(IEnumerable<IniEntry> entries, string? newLine = null)
    {
        return Csv.Rows(
            [Header, .. entries.Select(e => new[] { e.Section, e.Key, e.Value })],
            newLine);
    }
}
