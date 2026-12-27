using BannerText.Commands;
using SystemCommandLine.Spike.Common;

namespace BannerText;

/// <summary>
/// The whole of the app's start-up. The Spectre version builds a CommandApp, registers the examples, calls
/// CommonCommandApp.Configure (application name, version, strict parsing, case sensitivity, the custom help
/// provider) and expands the .options files, then catches CommandRuntimeException itself.
/// </summary>
/// <remarks>
/// Without the header, copyright, EXAMPLES section and <c>-!</c> alias that
/// <see cref="AppRunner.RunAsync"/> installs, this is a one-liner:
/// <c>new BannerTextCommand().Parse(args).InvokeAsync()</c>. Those pieces are what it takes to get
/// System.CommandLine's help close to this repo's house style - see notes.md.
/// </remarks>
internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            return await AppRunner.RunAsync(new BannerTextCommand(), args);
        }
        catch (Exception ex)
        {
            // System.CommandLine's own handler would print the whole stack trace, so AppRunner turns it off
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            return 2;
        }
    }
}
