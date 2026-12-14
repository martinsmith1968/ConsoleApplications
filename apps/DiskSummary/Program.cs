using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Extensions;
using DiskSummary.Commands;
using Spectre.Console.Cli;

namespace DiskSummary;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp();
            app.Configure(config =>
                {
                    config.AddCustomCommandWithExtensions<SpaceCommand>();

                    CommonCommandApp.Configure(config);
                }
            );

            return await app.RunAsync(CommonCommandApp.ExpandArguments(args));
        }
        catch (Exception e)
        {
            CommonCommandApp.DisplayError(CommonCommandApp.GetErrorMessage(e));
            return 1;
        }
    }
}
