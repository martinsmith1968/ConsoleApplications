using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console.Cli;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Check whether a key (or an element of an array) exists in a TOML file (exit code 0 if it does, 1 if not - nothing is printed)")]
public sealed class ValueExistsCommand : Command<ValueExistsCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "ValueExists";

    public sealed class Settings : TomlValueSettings;

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "server" ] },
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "ports", "-i", "2" ] },
        };
    }

    public static string[] GetNotes() =>
    [
        "The exit code is 0 if the key exists and 1 if it doesn't, so it can be used in a script's if / ||. Nothing is printed.",
    ];

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        return TommyTOMLFileService.ValueExists(table, settings.SectionName, settings.KeyName, settings.ValueIndex) ? 0 : 1;
    }
}
