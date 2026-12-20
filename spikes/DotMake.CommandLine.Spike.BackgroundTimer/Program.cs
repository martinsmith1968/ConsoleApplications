using System.CommandLine;
using BackgroundTimer.Commands;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer;

/// <summary>
/// The whole of the app's start-up. The Spectre version registers all eight commands (each with its aliases
/// and examples, via AddCustomCommandWithExtensions), calls CommonCommandApp.Configure and expands the
/// .options files, then catches and formats exceptions itself. Here the commands are found by the source
/// generator from the root command's Children, and DotMake's own exception handler reports what escapes a
/// command.
/// </summary>
internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        var theme = new CliTheme(CliTheme.Default)
        {
            HeadingCasing = CliNameCasingConvention.UpperCase,
        };

        var settings = new CliSettings
        {
            // Spectre's help provider writes "USAGE:" / "OPTIONS:"; DotMake's writes "Usage:" / "Options:".
            // The casing gets us "USAGE", but not the colon: HeadingCasing runs the heading through the same
            // name casing convention as a symbol name, which drops the punctuation, and HeadingNoColon = false
            // does not bring it back.
            Theme = theme,
        };

        // The repo's apps answer to -! for the version, because Spectre only allows letters as short names.
        // DotMake has no setting for it, but the parser it builds is System.CommandLine's, so the built-in
        // option can be given the extra alias before running.
        var parser = Cli.GetParser<BackgroundTimerCommand>(settings)
            .WithExamples(theme);

        foreach (var option in parser.RootCommand.Options.Where(o => o.Name == "--version"))
        {
            option.Aliases.Add("-!");
        }

        return await parser.RunAsync(args);
    }
}
