using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using TomlFileHandler.Exceptions;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Delete a Section or Value from a TOML file")]
public sealed class DeleteCommand : Command<DeleteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "delete";

    public sealed class Settings : TomlSectionSettings
    {
        [Description("The TOML Key name to delete (Default: delete the whole section)")]
        [CommandOption("-n|--KeyName", isRequired: false)]
        public string? KeyName { get; set; }

        public bool HasKeyName => !string.IsNullOrWhiteSpace(KeyName);

        public override ValidationResult Validate()
        {
            return !HasKeyName && !HasSectionName
                ? ValidationResult.Error($"Give the {nameof(KeyName)} to delete, or the {nameof(SectionName)} to delete")
                : base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "server" ] },
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        // The file is only written if something was deleted, so a missing key or section leaves it untouched
        if (settings.HasKeyName)
        {
            if (!TommyTOMLFileService.DeleteKey(table, settings.SectionName, settings.KeyName!))
                throw new ReturnCodeException(1, TommyTOMLFileService.KeyNotFoundMessage(settings.SectionName, settings.KeyName!));
        }
        else if (!TommyTOMLFileService.DeleteSection(table, settings.SectionName))
        {
            throw new ReturnCodeException(1, $"Section: {settings.SectionName} not found");
        }

        TommyTOMLFileService.WriteFile(table, settings.FileNameInfo.FullName);

        return 0;
    }
}
