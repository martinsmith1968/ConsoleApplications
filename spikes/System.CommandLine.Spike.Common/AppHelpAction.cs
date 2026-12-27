using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Invocation;

namespace SystemCommandLine.Spike.Common;

/// <summary>
/// The app's help: the header and copyright line, then System.CommandLine's own help, then an EXAMPLES
/// section. This is the System.CommandLine counterpart of <c>CommonHelpProvider</c>.
/// </summary>
/// <remarks>
/// <para>
/// It wraps the built-in <see cref="HelpAction"/> rather than extending it, because there is nothing to
/// extend: <c>HelpBuilder</c>, <c>HelpContext</c> and <c>TwoColumnHelpRow</c> are all <b>internal</b> in
/// every released System.CommandLine (2.0.0 onwards - only the 2.0.0-rc.1 preview made them public).
/// <see cref="HelpAction"/> is sealed, and its <c>Builder</c> property is typed as the internal
/// <c>HelpBuilder</c>, so it cannot be set either.
/// </para>
/// <para>
/// What is left is this: <see cref="HelpAction.Invoke"/> is public, so an action of our own can write
/// whatever it likes, call it, and write some more. That buys sections before and after the built-in help,
/// and nothing at all inside it - the headings, the column layout, the "[default: x]" suffix and the
/// placeholders are fixed. Anything that has to change there means writing the whole help by hand, walking
/// the command tree. Spectre and DotMake both hand over a layout to add sections to instead.
/// </para>
/// <para>
/// The shape of this class comes from <c>CustomHelpWriterAction</c> on the old
/// <c>feature/system-commandline-library</c> branch, which found the same seam.
/// </para>
/// </remarks>
public sealed class AppHelpAction(HelpAction inner) : SynchronousCommandLineAction
{
    /// <inheritdoc />
    /// <remarks>
    /// The built-in help action sets this, so that <c>--help</c> given alongside a bad argument still prints
    /// the help rather than the parse error. Matching it keeps that behaviour.
    /// </remarks>
    public override bool ClearsParseErrors => inner.ClearsParseErrors;

    /// <inheritdoc />
    public override int Invoke(ParseResult parseResult)
    {
        var output = parseResult.InvocationConfiguration.Output;

        WriteHeader(output);

        var result = inner.Invoke(parseResult);

        WriteExamples(output, parseResult.CommandResult.Command);

        return result;
    }

    /// <summary>
    /// The app name, version and description, then the copyright - the two lines Spectre's help provider
    /// writes from <c>SetApplicationName</c> / <c>SetApplicationVersion</c> and the assembly attributes, and
    /// DotMake writes from the assembly on its own. System.CommandLine writes neither.
    /// </summary>
    private static void WriteHeader(TextWriter output)
    {
        output.WriteLine(AppInfo.HeaderLine);

        if (!string.IsNullOrWhiteSpace(AppInfo.Copyright))
            output.WriteLine(AppInfo.Copyright);

        output.WriteLine();
    }

    /// <summary>
    /// The EXAMPLES section, for the commands that carry any. Written after the built-in help, because there
    /// is no way to place it anywhere else.
    /// </summary>
    /// <remarks>
    /// The root command's section gathers the examples of every command under it, as Spectre's does - that is
    /// the only place Spectre can show them. A subcommand's own help shows its own, which Spectre cannot do.
    /// </remarks>
    private static void WriteExamples(TextWriter output, Command command)
    {
        var lines = GetExampleLines(command).ToList();

        if (lines.Count == 0)
            return;

        output.WriteLine("Examples:");

        foreach (var line in lines)
        {
            output.WriteLine($"  {line}");
        }

        output.WriteLine();
    }

    /// <summary>The command's own examples, then those of everything under it, each as a whole command line.</summary>
    private static IEnumerable<string> GetExampleLines(Command command)
    {
        if (command is IHasExamples { Examples.Count: > 0 } withExamples)
        {
            var path = GetCommandPath(command);

            foreach (var example in withExamples.Examples)
            {
                yield return string.IsNullOrWhiteSpace(example) ? path : $"{path} {example}";
            }
        }

        if (command is not RootCommand)
            yield break;

        foreach (var child in command.Subcommands.Where(c => !c.Hidden))
        {
            foreach (var line in GetExampleLines(child))
            {
                yield return line;
            }
        }
    }

    /// <summary>The command as it is typed - "BackgroundTimer list" for a subcommand of BackgroundTimer.</summary>
    private static string GetCommandPath(Command command)
    {
        var names = new Stack<string>();

        for (var current = command; current is not null; current = current.Parents.OfType<Command>().FirstOrDefault())
        {
            names.Push(current is RootCommand ? AppInfo.Name : current.Name);
        }

        return string.Join(' ', names);
    }
}
