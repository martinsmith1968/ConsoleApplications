using System.Collections;
using System.ComponentModel;
using System.Text.RegularExpressions;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace VarList.Commands;

public enum SortOrder
{
    None = 0,
    Name,
    Value
}

public enum OutputFormat
{
    Grid = 0,
    Table
}

public class VarListCommand : Command<VarListCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => CommonCommandApp.DeriveCommandName<VarListCommand>();

    public sealed class Settings : CommonCommandSettings
    {
        [Description("Only show the variables whose name matches this - * matches any number of characters and ? a single one, and case is ignored")]
        [CommandOption("-s|--search")]
        public string SearchWildcard { get; set; }

        [Description("The property to order the variables by")]
        [CommandOption("-o|--order")]
        [DefaultValue(SortOrder.Name)]
        public SortOrder Order { get; set; }

        [Description("The set of variables to list")]
        [CommandOption("-t|--target")]
        [DefaultValue(EnvironmentVariableTarget.User)]
        public EnvironmentVariableTarget Target { get; set; }

        [Description("How to show the variables: as a plain grid, or as a table with borders")]
        [CommandOption("-f|--format")]
        [DefaultValue(OutputFormat.Grid)]
        public OutputFormat Format { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "-s", "JAVA*" ] },
            { [ "-t", "Machine", "-o", "Value", "-f", "Table" ] },
        };
    }

    /// <summary>Whether a variable name matches the search: <c>*</c> and <c>?</c> are wildcards, and case is ignored. No search matches everything.</summary>
    internal static bool Matches(string name, string wildcard)
    {
        if (string.IsNullOrEmpty(wildcard))
            return true;

        var pattern = "^" + Regex.Escape(wildcard).Replace(@"\*", ".*").Replace(@"\?", ".") + "$";

        return Regex.IsMatch(name, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
    }

    private static IList<KeyValuePair<string, string>> GetVariables(EnvironmentVariableTarget target, string search, SortOrder order)
    {
        var list = new List<KeyValuePair<string, string>>();

        var values = Environment.GetEnvironmentVariables(target);
        foreach (DictionaryEntry variable in values)
        {
            var name = Convert.ToString(variable.Key);
            if (Matches(name, search))
                list.Add(new KeyValuePair<string, string>(name, Convert.ToString(variable.Value)));
        }

        return order switch
        {
            SortOrder.None => list,
            SortOrder.Name => list.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase).ToList(),
            SortOrder.Value => list.OrderBy(x => x.Value, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => list
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var variables = GetVariables(settings.Target, settings.SearchWildcard, settings.Order);

        if (variables.Count == 0)
        {
            CommonCommandApp.DisplayError($"No {settings.Target} variables match '{settings.SearchWildcard}'");
            return 1;
        }

        if (settings.Format == OutputFormat.Table)
        {
            var table = new Table();
            table.AddColumn("Name");
            table.AddColumn("Value");

            foreach (var variable in variables)
                table.AddRow($"[yellow]{Markup.Escape(variable.Key)}[/]", Markup.Escape(variable.Value ?? string.Empty));

            AnsiConsole.Write(table);
        }
        else
        {
            var grid = new Grid();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddRow("Name", "Value");

            foreach (var variable in variables)
                grid.AddRow(Markup.Escape(variable.Key), Markup.Escape(variable.Value ?? string.Empty));

            AnsiConsole.Write(grid);
        }

        return 0;
    }
}
