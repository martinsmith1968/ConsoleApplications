using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Invocation;
using System.Text;

namespace SystemCommandLine.Spike.Common;

/// <summary>
/// The app's start-up, in one place - the System.CommandLine equivalent of
/// <c>CommonCommandApp.Configure</c>.
/// </summary>
public static class AppRunner
{
    /// <summary>
    /// The width to wrap help at when the output is redirected, where the real console width is not known.
    /// Matches <c>CommonCommandApp.RedirectedOutputWidth</c>.
    /// </summary>
    public const int RedirectedOutputWidth = 200;

    /// <summary>
    /// Installs the app's help and version output on the command tree, then parses and runs.
    /// </summary>
    /// <remarks>
    /// There is no "configuration" object to hand these settings to: strict parsing
    /// (<see cref="Command.TreatUnmatchedTokensAsErrors"/>) and case sensitive names are already the defaults,
    /// so most of what <c>CommonCommandApp.Configure</c> does has nothing to answer to. What is left - the
    /// help, the version and the error format - has to be installed symbol by symbol, or handled around the
    /// call.
    /// </remarks>
    public static async Task<int> RunAsync(RootCommand root, string[] args)
    {
        // Spectre sets this itself; System.CommandLine writes through Console.Out as it finds it, so the
        // "©" in the copyright line comes out as "?" on a console still using the OEM code page.
        TryUseUtf8Output();

        Customise(root);

        var parserConfiguration = ParserConfiguration();

        var invocation = new InvocationConfiguration
        {
            // Plain TextWriters, so tests need none of the AnsiConsole juggling in BaseOutputTest.
            // Spectre needs an IAnsiConsole; DotMake has the same pair on CliSettings.
            Output = Console.Out,
            Error = Console.Error,

            // On by default, and it prints the whole stack trace - where the apps print "ERROR: <message>".
            // Turning it off lets the exception reach the app's own try/catch in Program.cs, as it does under
            // Spectre's PropagateExceptions().
            EnableDefaultExceptionHandler = false,
        };

        var parseResult = root.Parse(args, parserConfiguration);

        // An app run with no arguments at all shows its help, as it does under Spectre. Here it is a parse
        // error - "Required command was not provided", or a missing required argument - so the help has to be
        // asked for explicitly. Spectre's exit code differs between the two shapes: 0 for a multi command app,
        // where picking a command is all that was missing, and 1 for a single command app, where a required
        // argument really is absent.
        if (args.Length == 0 && parseResult.Action is ParseErrorAction)
        {
            await root.Parse("--help", parserConfiguration).InvokeAsync(invocation);

            return root.Subcommands.Count > 0 ? 0 : 1;
        }

        // Any other parse error would print every message and then the whole help, where the apps print
        // "ERROR: <message>" and nothing else. ParseResult.Action has no setter and ParseErrorAction cannot be
        // replaced through configuration, so the only way to change it is to notice it here and not invoke.
        if (parseResult.Action is ParseErrorAction)
        {
            foreach (var error in parseResult.Errors)
            {
                Console.Error.WriteLine($"ERROR: {error.Message}");
            }

            return 1;
        }

        return await parseResult.InvokeAsync(invocation);
    }

    /// <summary>
    /// Response files (<c>@file</c>) are on by default. The <c>.options</c> files the apps read would hook in
    /// through <see cref="System.CommandLine.ParserConfiguration.ResponseFileTokenReplacer"/>, which is the
    /// only seam for rewriting the arguments before they are parsed.
    /// </summary>
    private static ParserConfiguration ParserConfiguration() => new();

    /// <summary>
    /// Replaces the help and version actions on every command in the tree with the app's own.
    /// </summary>
    /// <remarks>
    /// The root's help and version options are recursive, so in practice this finds one of each - but a
    /// command is free to carry its own, so the walk is worth doing.
    /// </remarks>
    private static void Customise(Command command)
    {
        foreach (var option in command.Options)
        {
            switch (option)
            {
                case HelpOption { Action: HelpAction builtIn } help:
                    builtIn.MaxWidth = HelpWidth();
                    help.Action = new AppHelpAction(builtIn);
                    break;

                // The repo's apps answer to -! for the version, because Spectre only allows letters as short
                // names. The alias can simply be added - System.CommandLine does not mind the punctuation.
                case VersionOption { Action: not AppVersionAction } version:
                    version.Aliases.Add("-!");
                    version.Action = new AppVersionAction();
                    break;
            }
        }

        foreach (var child in command.Subcommands)
        {
            Customise(child);
        }
    }

    /// <summary>
    /// The real console width, or <see cref="RedirectedOutputWidth"/> when there is no console to ask -
    /// System.CommandLine would otherwise wrap at its own default. The same rule as
    /// <c>CommonCommandApp.Configure</c> applies to Spectre's profile width.
    /// </summary>
    private static int HelpWidth() =>
        Console.IsOutputRedirected ? RedirectedOutputWidth : Console.WindowWidth;

    private static void TryUseUtf8Output()
    {
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false);
        }
        catch (IOException)
        {
            // No console to set the encoding on (output redirected to a closed handle) - nothing to do
        }
    }
}
