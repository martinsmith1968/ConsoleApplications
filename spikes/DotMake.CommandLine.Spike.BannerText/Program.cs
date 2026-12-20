using System.CommandLine;
using BannerText.Commands;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BannerText;

/// <summary>
/// The whole of the app's start-up. The Spectre version builds a CommandApp, registers the examples, calls
/// CommonCommandApp.Configure (application name, version, strict parsing, case sensitivity, the custom help
/// provider) and expands the .options files, then catches CommandRuntimeException itself.
/// </summary>
/// <remarks>
/// Without the CliSettings and the alias below, this is a one-liner: <c>Cli.RunAsync&lt;BannerTextCommand&gt;(args)</c>.
/// Those two pieces are what it takes to get DotMake's help close to this repo's house style - see notes.md.
/// </remarks>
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
            Theme = theme,
        };

        // The repo's apps answer to -! for the version, because Spectre only allows letters as short names
        var parser = Cli.GetParser<BannerTextCommand>(settings)
            .WithExamples(theme);

        foreach (var option in parser.RootCommand.Options.Where(o => o.Name == "--version"))
        {
            option.Aliases.Add("-!");
        }

        return await parser.RunAsync(args);
    }
}
