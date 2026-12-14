using ConsoleApplications.Common.CommandLine;
using Spectre.Console;

namespace ConsoleApplications.Tests.Common;

/// <summary>
/// Creates the Spectre console that tests capture output from - plain text, at a known width, wherever the
/// tests run.
/// </summary>
public static class TestConsole
{
    /// <summary>
    /// A console that writes plain text (no colours or control codes) to <paramref name="writer"/>, at the same
    /// width as a real app writing to a redirected output, so output can be snapshotted.
    /// </summary>
    public static IAnsiConsole CreatePlain(TextWriter writer)
    {
        var console = AnsiConsole.Create(PlainSettings(writer));

        console.Profile.Width = CommonCommandApp.RedirectedOutputWidth;

        return console;
    }

    /// <summary>The settings <see cref="CreatePlain"/> builds its console from.</summary>
    public static AnsiConsoleSettings PlainSettings(TextWriter writer)
    {
        return new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,

            // Spectre's profile enrichers detect the build server they are running on (GitHub Actions sets
            // GITHUB_ACTIONS) and turn ANSI back on over the top of the settings above, so output that is plain
            // locally arrives full of escape codes in CI. Nothing here wants enriching - keep them all out.
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },

            Out = new AnsiConsoleOutput(writer),
        };
    }
}
