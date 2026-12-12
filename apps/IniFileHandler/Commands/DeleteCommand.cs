using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Delete a key from a section of an INI file")]
public sealed class DeleteCommand : Command<DeleteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "delete";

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
        // Throwing from the update leaves the file untouched, so a missing key doesn't rewrite it
        IniFileService.UpdateFile(
            settings.FileNameInfo.FullName,
            data =>
            {
                if (!IniFileService.RemoveKey(data, settings.SectionName, settings.KeyName))
                    throw new KeyNotFoundException(IniFileService.KeyNotFoundMessage(settings.SectionName, settings.KeyName));
            });

        return 0;
    }
}
