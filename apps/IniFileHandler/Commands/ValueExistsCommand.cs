using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Check whether a key exists in a section of an INI file (exit code 0 if it does, 1 if not - nothing is printed)")]
public sealed class ValueExistsCommand : Command<ValueExistsCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "ValueExists";

    public sealed class Settings : IniKeySettings;

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database", "-k", "Server" ] },
        };
    }

    public static string[] GetNotes() =>
    [
        "The exit code is 0 if the key exists and 1 if it doesn't, so it can be used in a script's if / ||. Nothing is printed.",
    ];

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var data = IniFileService.ReadFile(settings.FileNameInfo.FullName);

        return IniFileService.TryGetValue(data, settings.SectionName, settings.KeyName, out _) ? 0 : 1;
    }
}
