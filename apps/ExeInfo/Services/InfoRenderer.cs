using Spectre.Console;
using Spectre.Console.Rendering;

namespace ExeInfo.Services;

public static class InfoRenderer
{
    /// <summary>A line naming the file, above its tables (when there is more than one file).</summary>
    public static void WriteFileHeading(string fileName)
    {
        // Text, not markup: a file name can contain "[" too
        AnsiConsole.Write(new Rule(Markup.Escape(fileName)) { Justification = Justify.Left, Style = new Style(Color.Grey) });
    }

    public static void Write(InfoTable info)
    {
        var title = new Style(decoration: Decoration.Bold);

        if (info.Rows.Count == 0)
        {
            AnsiConsole.Write(new Text($"{info.Title}: (none)", title));
            AnsiConsole.WriteLine();
            return;
        }

        var table = new Table { Title = new TableTitle(info.Title, title) };

        for (var i = 0; i < info.Columns.Count; i++)
        {
            var column = new TableColumn(new Text(info.Columns[i]));
            if (info.RightAlignedColumns?.Contains(i) == true)
                column.RightAligned();

            table.AddColumn(column);
        }

        foreach (var row in info.Rows)
        {
            // Text, not markup: the values come from the file, and can contain anything (including "[")
            table.AddRow(row.Select(cell => (IRenderable)new Text(cell)));
        }

        AnsiConsole.Write(table);
    }
}
