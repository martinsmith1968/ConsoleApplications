using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Extensions;
using Spectre.Console.Cli;
using TomlFileHandler.Commands;
using TomlFileHandler.Exceptions;

namespace TomlFileHandler;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.AddCustomCommandWithExtensions<GetCommand>();
                config.AddCustomCommandWithExtensions<SetCommand>();
                config.AddCustomCommandWithExtensions<DeleteCommand>();
                config.AddCustomCommandWithExtensions<ExportCommand>();
                config.AddCustomCommandWithExtensions<ValueExistsCommand>();
                config.AddCustomCommandWithExtensions<SectionExistsCommand>();

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments(args));
        }
        catch (ReturnCodeException e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return e.ReturnCode;
        }
        catch (Exception e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return 1;
        }
    }
}
