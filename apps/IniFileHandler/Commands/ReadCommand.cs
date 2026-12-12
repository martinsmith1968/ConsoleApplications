using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Read a key's value from a section of an INI file")]
public sealed class ReadCommand : Command<ReadCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "read";

    public sealed class Settings : IniKeySettings;

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database", "-k", "Server" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var data = IniFileService.ReadFile(settings.FileNameInfo.FullName);

        if (!IniFileService.TryGetValue(data, settings.SectionName, settings.KeyName, out var value))
        {
            CommonCommandApp.DisplayError($"Key not found: {settings.KeyName}" +
                                          (string.IsNullOrEmpty(settings.SectionName) ? string.Empty : $" (in section: {settings.SectionName})"));
            return 1;
        }

        if (!string.IsNullOrEmpty(value))
            Console.Out.WriteLine(value);

        return 0;
    }
}
