using System.Text.Encodings.Web;
using System.Text.Json;

namespace ExeInfo.Services;

/// <summary>
/// Writes the information as JSON: an array with an object for each file, holding the file's name and its tables. A table
/// has its title, its column headings and its rows, each row an object keyed by the column headings. The layout is the
/// same however many files there are. The values are the text shown in the tables (so a number is a string, as it is
/// in the CSV).
/// </summary>
public static class JsonRenderer
{
    public static string ToJson(IEnumerable<FileReport> reports)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // it is data, not HTML - keep the values readable
        };

        var files = reports.Select(report => new Dictionary<string, object?>
        {
            ["file"] = report.FileName,
            ["tables"] = report.Tables.Select(ToObject).ToList(),
        });

        return JsonSerializer.Serialize(files, options) + Environment.NewLine;
    }

    private static Dictionary<string, object?> ToObject(InfoTable table) => new()
    {
        ["title"] = table.Title,
        ["columns"] = table.Columns,
        ["rows"] = table.Rows.Select(row => ToRow(table.Columns, row)).ToList(),
    };

    private static Dictionary<string, string> ToRow(IReadOnlyList<string> columns, IReadOnlyList<string> row)
    {
        var item = new Dictionary<string, string>();
        for (var i = 0; i < columns.Count; i++)
            item[columns[i]] = row[i];

        return item;
    }
}
