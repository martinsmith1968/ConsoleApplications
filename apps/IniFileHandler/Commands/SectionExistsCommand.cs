using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Check whether a section exists in an INI file (exit code 0 if it does, 1 if not - nothing is printed)")]
public sealed class SectionExistsCommand : Command<SectionExistsCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "SectionExists";

    public sealed class Settings : IniFileSettings
    {
        [Description("The Section name to look for")]
        [CommandOption("-s|--SectionName", isRequired: true)]
        public string SectionName { get; set; } = null!;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database" ] },
        };
    }

    public static string[] GetNotes() =>
    [
        "The exit code is 0 if the section exists and 1 if it doesn't, so it can be used in a script's if / ||. Nothing is printed.",
    ];

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var data = IniFileService.ReadFile(settings.FileNameInfo.FullName);

        return IniFileService.SectionExists(data, settings.SectionName) ? 0 : 1;
    }
}
