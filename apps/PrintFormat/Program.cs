using ConsoleApplications.Common.CommandLine;
using PrintFormat.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PrintFormat;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp<PrintFormatCommand>();
            app.Configure(config =>
            {
                PrintFormatCommand.GetExamples().ToList().ForEach(e => config.AddExample(e));

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments<PrintFormatCommand>(args));
        }
        catch (CommandRuntimeException ex)
        {
            AnsiConsole.MarkupLine($"[red]ERROR:[/] {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteException(ex, ExceptionFormats.ShortenEverything);
            return 2;
        }
    }
}
