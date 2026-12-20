namespace DotMake.CommandLine.Spike.Common;

/// <summary>
/// Example command lines for a command, shown in an EXAMPLES section of its help by
/// <see cref="ExamplesHelpBuilder"/>.
/// </summary>
/// <remarks>
/// The Spectre equivalent is <c>config.AddExample(["list", "-o", "Csv"])</c>, fed from
/// <c>ICustomCommand.GetExamples()</c>. Each example here is everything that follows the command itself - the
/// app name, and the command name for a subcommand, are added when the help is written, so an example cannot
/// go stale when a command is renamed.
/// </remarks>
/// <example>
/// <code>
/// [CliCommand(Name = "list", Description = "List all the Stopwatches")]
/// [CliExamples("", "-s Elapsed -r", "-o Csv")]
/// public class ListCommand;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class)]
public sealed class CliExamplesAttribute(params string[] examples) : Attribute
{
    /// <summary>The examples, each one the arguments that follow the command (empty for the command on its own).</summary>
    public string[] Examples { get; } = examples;
}
