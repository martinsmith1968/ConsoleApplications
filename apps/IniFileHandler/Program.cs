using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Extensions;
using IniFileHandler.Commands;
using Spectre.Console.Cli;

namespace IniFileHandler;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.AddCustomCommandWithExtensions<ReadCommand>();
                config.AddCustomCommandWithExtensions<WriteCommand>();
                config.AddCustomCommandWithExtensions<DeleteCommand>();
                config.AddCustomCommandWithExtensions<RemoveCommand>();
                config.AddCustomCommandWithExtensions<ExportCommand>();
                config.AddCustomCommandWithExtensions<ValueExistsCommand>();
                config.AddCustomCommandWithExtensions<SectionExistsCommand>();

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments(args));
        }
        catch (Exception e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return 1;
        }
    }
}
