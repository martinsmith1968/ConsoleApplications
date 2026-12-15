using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Delete a key from a section of an INI file")]
public sealed class DeleteCommand : Command<DeleteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "delete";

    public sealed class Settings : IniKeySettings
    {
        [Description("Don't fail if the key (or its section) isn't there - so the command can be repeated safely")]
        [CommandOption("-m|--IgnoreMissing", isRequired: false)]
        [DefaultValue(false)]
        public bool IgnoreMissing { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database", "-k", "Server" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        // A missing key leaves the file untouched - it is an error, unless it is being ignored
        IniFileService.TryUpdateFile(
            settings.FileNameInfo.FullName,
            data =>
            {
                if (IniFileService.RemoveKey(data, settings.SectionName, settings.KeyName))
                    return true;

                return settings.IgnoreMissing
                    ? false
                    : throw new KeyNotFoundException(IniFileService.KeyNotFoundMessage(settings.SectionName, settings.KeyName));
            });

        return 0;
    }
}
