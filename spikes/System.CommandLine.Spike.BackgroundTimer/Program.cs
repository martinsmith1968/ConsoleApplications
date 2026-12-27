using BackgroundTimer.Commands;
using SystemCommandLine.Spike.Common;

namespace BackgroundTimer;

/// <summary>
/// The whole of the app's start-up. The Spectre version registers all eight commands (each with its aliases
/// and examples, via AddCustomCommandWithExtensions), calls CommonCommandApp.Configure and expands the
/// .options files, then catches and formats exceptions itself.
/// </summary>
/// <remarks>
/// The commands register themselves in the root command's constructor, so there is nothing to register here.
/// The try/catch stays, because System.CommandLine's own exception handler prints the whole stack trace
/// rather than the message - see notes.md.
/// </remarks>
internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            return await AppRunner.RunAsync(new BackgroundTimerCommand(), args);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"ERROR: {e.Message}");
            return 1;
        }
    }
}
