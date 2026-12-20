using ConsoleApplications.Common.CommandLine;
using ExeInfo.Commands;
using Spectre.Console.Cli;

namespace ExeInfo;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp<InfoCommand>();
            app.Configure(config =>
            {
                InfoCommand.GetExamples().ToList().ForEach(e => config.AddExample(e));

                CommonCommandApp.Configure(config);
            });

            return await app.RunAsync(CommonCommandApp.ExpandArguments<InfoCommand>(args));
        }
        catch (Exception e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return 1;
        }
    }
}
