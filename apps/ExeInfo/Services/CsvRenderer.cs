using ConsoleApplications.Common.Services;

namespace ExeInfo.Services;

/// <summary>
/// Writes the information as CSV. The tables have different columns, so each table is a block of its own - a header row,
/// then a row for every row of the table (from every file) - with the blocks separated by a blank line. Every row starts
/// with the name of its table (and, if <c>includeFile</c> is set, the file it is about) so it can be told apart from
/// the others.
/// </summary>
public static class CsvRenderer
{
    public const string FileColumn = "File";
    public const string TableColumn = "Table";

    public static string ToCsv(IEnumerable<FileReport> reports, bool includeFile, string? newLine = null)
    {
        newLine ??= Environment.NewLine;

        // One block for each table - the same table from several files goes in the same block
        var blocks = new List<(string Title, IReadOnlyList<string> Columns, List<IReadOnlyList<string>> Rows)>();

        foreach (var report in reports)
        {
            foreach (var table in report.Tables)
            {
                var block = blocks.FirstOrDefault(b => b.Title == table.Title && b.Columns.SequenceEqual(table.Columns));
                if (block.Rows is null)
                {
                    block = (table.Title, table.Columns, []);
                    blocks.Add(block);
                }

                foreach (var row in table.Rows)
                {
                    IEnumerable<string> prefix = includeFile ? [report.FileName, table.Title] : [table.Title];
                    block.Rows.Add([.. prefix, .. row]);
                }
            }
        }

        var csv = new System.Text.StringBuilder();

        foreach (var (title, columns, rows) in blocks)
        {
            if (csv.Length > 0)
                csv.Append(newLine);

            IEnumerable<string> headerPrefix = includeFile ? [FileColumn, TableColumn] : [TableColumn];
            csv.Append(Csv.Rows([[.. headerPrefix, .. columns], .. rows], newLine));
        }

        return csv.ToString();
    }
}
