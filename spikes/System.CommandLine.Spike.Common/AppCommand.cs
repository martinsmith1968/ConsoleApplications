using System.CommandLine;

namespace SystemCommandLine.Spike.Common;

/// <summary>
/// A command that carries example command lines, for <see cref="AppHelpAction"/> to write in an EXAMPLES
/// section.
/// </summary>
/// <remarks>
/// System.CommandLine has no attributes at all - a command is an object, not a decorated class - so examples
/// are carried on the object rather than declared with something like Spectre's <c>config.AddExample</c> or
/// the <c>[CliExamples]</c> attribute the DotMake spike added. Each example is everything that follows the
/// command itself; the app name, and the command name for a subcommand, are added when the help is written,
/// so an example cannot go stale when a command is renamed.
/// </remarks>
public interface IHasExamples
{
    /// <summary>The examples, each one the arguments that follow the command (empty for the command alone).</summary>
    IReadOnlyList<string> Examples { get; }
}

/// <summary>
/// A subcommand with examples - "BackgroundTimer list" and the rest.
/// </summary>
/// <remarks>
/// <see cref="Command"/> and <see cref="RootCommand"/> are separate classes with no shared base below
/// <see cref="Symbol"/>, so this and <see cref="AppRootCommand"/> cannot share an implementation.
/// </remarks>
public class AppCommand(string name, string? description = null) : Command(name, description), IHasExamples
{
    /// <inheritdoc />
    public IReadOnlyList<string> Examples { get; init; } = [];
}

/// <summary>The app itself - the root command, with the examples it wants listed under its own help.</summary>
public class AppRootCommand(string? description = null) : RootCommand(description ?? string.Empty), IHasExamples
{
    /// <inheritdoc />
    public IReadOnlyList<string> Examples { get; init; } = [];
}
