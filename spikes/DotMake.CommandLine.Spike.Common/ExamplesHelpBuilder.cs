using System.CommandLine;
using System.Globalization;
using System.Reflection;
using DotMake.CommandLine.Help;

namespace DotMake.CommandLine.Spike.Common;

/// <summary>
/// DotMake's help builder, with an EXAMPLES section added for the commands that declare any with
/// <see cref="CliExamplesAttribute"/>. Install it with <see cref="CliParserExtensions.WithExamples"/>.
/// </summary>
/// <remarks>
/// This is the DotMake counterpart of <c>CommonHelpProvider</c>, and it works the same way: DotMake's help is
/// a layout - a list of section writers - and <see cref="CliHelpBuilder.GetLayout"/> is virtual, so a section
/// can be appended to it. The same hook would carry the NOTES section and the <c>{Now:yyyy}</c> expansion in
/// the copyright line, which are the other two things <c>CommonHelpProvider</c> adds that DotMake has no
/// answer for.
/// </remarks>
public class ExamplesHelpBuilder : CliHelpBuilder
{
    /// <summary>The key of the root command, which is named after the executable rather than by its class.</summary>
    private const string RootKey = "";

    private readonly Dictionary<string, string[]> _examples;

    /// <param name="theme">The theme to write with - the heading follows its casing and style, as the built-in sections do.</param>
    /// <param name="maxWidth">The width to wrap at, as <see cref="CustomHelpAction.MaxWidth"/> says.</param>
    /// <param name="assemblies">The assemblies holding the command classes (the calling assembly, by default).</param>
    public ExamplesHelpBuilder(CliTheme theme, int maxWidth, params Assembly[] assemblies)
        : base(theme, maxWidth)
    {
        _examples = Collect(assemblies.Length > 0 ? assemblies : [Assembly.GetCallingAssembly()]);
    }

    /// <inheritdoc />
    public override IEnumerable<Func<HelpContext, bool>> GetLayout(HelpContext context)
        => [.. base.GetLayout(context), WriteExamplesSection];

    /// <summary>
    /// Writes the EXAMPLES section, or nothing at all (returning false) if the command has no examples.
    /// </summary>
    /// <remarks>
    /// The root command's section gathers the examples of every command under it, as Spectre's does - that is
    /// the only place Spectre can show them. A subcommand's own help shows its own, which Spectre cannot do.
    /// </remarks>
    public virtual bool WriteExamplesSection(HelpContext context)
    {
        var lines = GetExampleLines(context.Command).ToList();

        if (lines.Count == 0)
            return false;

        var heading = Theme.HeadingNoColon ? "Examples" : "Examples:";

        context.Output.WriteLine(
            Theme.HeadingStyle ?? CliStyle.Plain,
            CliStringUtil.ToCase(heading, Theme.HeadingCasing, CultureInfo.CurrentCulture, false));

        foreach (var line in lines)
        {
            context.Output.WriteLine(CliStyle.Plain, $"  {line}");
        }

        return true;
    }

    /// <summary>The command's own examples, then those of everything under it, each as a whole command line.</summary>
    private IEnumerable<string> GetExampleLines(Command command)
    {
        var key = command is RootCommand ? RootKey : command.Name;

        if (_examples.TryGetValue(key, out var examples))
        {
            var path = GetCommandPath(command);

            foreach (var example in examples)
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
            names.Push(current.Name);
        }

        return string.Join(' ', names);
    }

    /// <summary>
    /// The examples declared in the given assemblies, keyed by the command name they belong to.
    /// </summary>
    /// <remarks>
    /// A command is found by its <see cref="CliCommandAttribute.Name"/>, or as the root command if it has no
    /// parent. A subcommand that leaves DotMake to generate its name is not matched - best effort, and enough
    /// for apps that name their commands, as the ones here do.
    /// </remarks>
    private static Dictionary<string, string[]> Collect(Assembly[] assemblies)
    {
        var result = new Dictionary<string, string[]>(StringComparer.Ordinal);

        var commands = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t.GetCustomAttribute<CliCommandAttribute>() is not null)
            .ToList();

        var children = commands
            .SelectMany(t => t.GetCustomAttribute<CliCommandAttribute>()?.Children ?? [])
            .ToHashSet();

        foreach (var type in commands)
        {
            var examples = type.GetCustomAttribute<CliExamplesAttribute>()?.Examples;
            if (examples is null or { Length: 0 })
                continue;

            var command = type.GetCustomAttribute<CliCommandAttribute>()!;

            var key = !string.IsNullOrWhiteSpace(command.Name) ? command.Name
                : command.Parent is null && !children.Contains(type) ? RootKey
                : null;

            if (key is not null)
                result[key] = examples;
        }

        return result;
    }
}
