using ConsoleApplications.Common.CommandLine;
using FigLetText.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

namespace FigLetText;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp<FigletCommand>();
            app.Configure(config =>
            {
                FigletCommand.GetExamples().ToList().ForEach(e => config.AddExample(e));

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments<FigletCommand>(args));
        }
        catch (CommandRuntimeException ex)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(ex));
            return 1;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteException(ex, ExceptionFormats.ShortenEverything);
            return 2;
        }
    }
}
