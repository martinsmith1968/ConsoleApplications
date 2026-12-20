using CsvHelper;

namespace ConsoleApplications.Common.Services;

/// <summary>
/// Writes CSV, using <a href="https://joshclose.github.io/CsvHelper/">CsvHelper</a>: fields are quoted where they contain a
/// comma, a quote or a line break, and quotes are doubled.
/// </summary>
/// <remarks>
/// A field that starts with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, a tab or a carriage return would be run as a formula
/// when the CSV is opened in a spreadsheet (CSV injection) - and the values written here can come from anywhere (the
/// contents of a file, say). So such a field is written with a <c>'</c> in front of it, which a spreadsheet takes to mean
/// "this is text": the value is kept, but is only ever shown, never run. (This includes a negative number, like
/// <c>-1</c>, which is written as <c>'-1</c>.)
/// </remarks>
public static class Csv
{
    /// <summary>A single field, quoted if it needs to be.</summary>
    public static string Field(string? value) => Row([value]);

    /// <summary>A single record (without a line ending).</summary>
    public static string Row(IEnumerable<string?> fields)
    {
        // A record is always ended, so write it with a known line ending and take that off again
        const string newLine = "\n";

        var record = Rows([fields], newLine);

        return record[..^newLine.Length];
    }

    /// <summary>Records, each ended by <paramref name="newLine"/> (the platform's, if not given).</summary>
    public static string Rows(IEnumerable<IEnumerable<string?>> rows, string? newLine = null)
    {
        var options = new CsvWriterOptions
        {
            NewLine = newLine ?? Environment.NewLine,
            Quoting = CsvQuoting.WhenNeeded,
            Injection = CsvInjection.Escape,  // a field that looks like a formula is stored as text (see the remarks)
            HasHeader = false,                // there is no header record as such - the first row is just a row
            ValidateFieldCount = false,       // and the rows needn't all be the same length
        };

        using var text = new StringWriter();

        using (var csv = CsvWriter.Create(text, options, leaveOpen: true))
        {
            foreach (var row in rows)
            {
                foreach (var field in row)
                    csv.WriteField(field);

                csv.EndRecord();
            }

            csv.Flush();
        }

        return text.ToString();
    }
}
