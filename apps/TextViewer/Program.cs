using ConsoleApplications.Common.CommandLine;
using Spectre.Console.Cli;
using TextViewer.Commands;
using TextViewer.Services;

namespace TextViewer;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp<ViewCommand>();
            app.Configure(config =>
            {
                ViewCommand.GetExamples().ToList().ForEach(e => config.AddExample(e));

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments<ViewCommand>(StandardInput.Translate(args)));
        }
        catch (Exception e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return 1;
        }
    }
}
