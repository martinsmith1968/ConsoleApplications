namespace ConsoleApplications.Common.Interfaces;

public interface ICustomCommand
{
    public abstract static string GetCommandName();

    /// <summary>
    /// Alternative names the command can also be invoked by (e.g. "mon" for "month"). Aliases work anywhere
    /// the command name does, including when looking for the command's <c>.options</c> file - which is always
    /// named after <see cref="GetCommandName"/>, whichever name was typed.
    /// </summary>
    public virtual static string[] GetAliases() => [ ];

    public virtual static IList<string[]> GetExamples() => [ ];

    public virtual static string[] GetNotes() => [ ];
}
