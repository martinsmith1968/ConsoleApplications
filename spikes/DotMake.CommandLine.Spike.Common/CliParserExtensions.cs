using System.CommandLine;
using System.CommandLine.Help;
using System.Reflection;
using DotMake.CommandLine.Help;

namespace DotMake.CommandLine.Spike.Common;

public static class CliParserExtensions
{
    /// <summary>
    /// Replaces the help builder of every help option in the command tree with an
    /// <see cref="ExamplesHelpBuilder"/>, so that the help gains an EXAMPLES section.
    /// </summary>
    /// <remarks>
    /// There is no setting for this: DotMake builds a <c>System.CommandLine</c> parser, whose help option
    /// carries a <see cref="CustomHelpAction"/>, whose <see cref="CustomHelpAction.Builder"/> is public and
    /// settable. <see cref="Cli.GetParser{TDefinition}(CliSettings)"/> hands the parser over before it runs,
    /// which is the one seam this needs.
    /// </remarks>
    public static CliParser WithExamples(this CliParser parser, CliTheme? theme = null, params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
            assemblies = [Assembly.GetCallingAssembly()];

        foreach (var action in GetHelpActions(parser.RootCommand))
        {
            action.Builder = new ExamplesHelpBuilder(theme ?? CliTheme.Default, action.MaxWidth, assemblies);
        }

        return parser;
    }

    /// <summary>
    /// The help action of the command and of everything under it. The root's help option is recursive, so in
    /// practice this is one action - but a command is free to have its own.
    /// </summary>
    private static IEnumerable<CustomHelpAction> GetHelpActions(Command command)
    {
        foreach (var option in command.Options.OfType<HelpOption>())
        {
            if (option.Action is CustomHelpAction action)
                yield return action;
        }

        foreach (var child in command.Subcommands)
        {
            foreach (var action in GetHelpActions(child))
            {
                yield return action;
            }
        }
    }
}
