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
                CommonCommandApp.Configure(config);

                config.AddExample("readme.md");
                config.AddExample("readme.md", "--LineNumbers");
                config.AddExample("Program.cs", "-n", "--Tabs", "2");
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
