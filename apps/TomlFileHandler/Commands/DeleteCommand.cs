using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console.Cli;

namespace TomlFileHandler.Commands;

[Description("Delete a Section or Value from a TOML file")]
public sealed class DeleteCommand : Command<DeleteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "delete";

    public sealed class Settings : TomlSectionSettings
    {
    }

    // TODO
    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
