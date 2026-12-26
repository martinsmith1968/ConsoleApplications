using ConsoleApplications.Common.CommandLine;
using PauseN.Configuration;
using Spectre.Console.Cli;

namespace PauseN;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp<PauseNCommand>();
            app.Configure(config =>
            {
                PauseNCommand.GetExamples().ToList().ForEach(e => config.AddExample(e));

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments<PauseNCommand>(args));
        }
        catch (Exception e)
        {
            Console.WriteLine($"ERROR: {e.Message}");
            return 1;
        }
    }
}
