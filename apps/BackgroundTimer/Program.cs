using BackgroundTimer.Commands;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Extensions;
using Spectre.Console.Cli;

namespace BackgroundTimer;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.AddCustomCommandWithExtensions<ListCommand>();
                config.AddCustomCommandWithExtensions<StartCommand>();
                config.AddCustomCommandWithExtensions<StopCommand>();
                config.AddCustomCommandWithExtensions<CancelCommand>();
                config.AddCustomCommandWithExtensions<ElapsedCommand>();
                config.AddCustomCommandWithExtensions<PauseCommand>();
                config.AddCustomCommandWithExtensions<ResumeCommand>();
                config.AddCustomCommandWithExtensions<PurgeCommand>();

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
