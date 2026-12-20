using SpecialFolders.Commands;
using SpecialFolders.Writers.Interfaces;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace SpecialFolders.Writers;

/// <summary>
///
/// </summary>
/// <seealso cref="SpecialFolders.Writers.Interfaces.IWriter" />
/// <remarks>
/// See: https://spectreconsole.net/widgets/grid
/// </remarks>
internal class GridWriter : IWriter
{
    public Task WriteOutputAsync(List<KeyValuePair<Environment.SpecialFolder, string>> items, SpecialFoldersCommand.Settings settings)
    {
        var grid = new Grid();

        if (settings.ShowLineNumbers)
        {
            grid.AddColumn(new GridColumn() { Alignment = Justify.Right });
        }
        if (settings.ShowFolderId)
        {
            grid.AddColumn();
        }
        grid.AddColumn();
        grid.AddColumn();

        // The header row has a cell for each of the columns above - and no more
        var headerStyle = new Style(Color.Green);
        var header = new List<IRenderable>();
        if (settings.ShowLineNumbers)
        {
            header.Add(new Text("#", headerStyle));
        }
        if (settings.ShowFolderId)
        {
            header.Add(new Text("Id", headerStyle));
        }
        header.Add(new Text("Name", headerStyle));
        header.Add(new Text("Location", headerStyle));

        grid.AddRow(header.ToArray());

        var lineNumber = 0;
        foreach (var sf in items)
        {
            var data = new List<string>();

            if (settings.ShowLineNumbers)
            {
                data.Add((++lineNumber).ToString());
            }

            if (settings.ShowFolderId)
            {
                data.Add(((int)sf.Key).ToString());
            }
            data.Add(sf.Key.ToString());
            data.Add(sf.Value);

            grid.AddRow(data.ToArray());
        }

        AnsiConsole.Write(grid);

        return Task.CompletedTask;
    }
}
