using System.CommandLine;
using BackgroundTimer.Services;
using SystemCommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

/// <summary>
/// Options for every command: where the timers are kept, and how much to say. The Spectre version of this is
/// a <c>TimerSettings</c> class derived from <c>CommonCommandSettings</c> (which adds the
/// <c>--ignore-*-arguments-file</c> options); System.CommandLine has no equivalent of the <c>.options</c>
/// files, so there is nothing more to inherit.
/// </summary>
/// <remarks>
/// <para>
/// Shared options are shared <b>objects</b>, not inherited properties - there is nothing to inherit, because
/// nothing is read off a class. A base command that owns them and adds them in its constructor is the closest
/// equivalent, and it also fixes the order: the shared options are added first, so the help lists them before
/// the command's own, as Spectre does.
/// </para>
/// <para>
/// The alternative is <c>Recursive = true</c> on options declared once on the root command - the same feature
/// DotMake has, and the thing Spectre cannot do at all. That would list them under the root's help instead of
/// each command's, so it is not what this app wants.
/// </para>
/// </remarks>
public abstract class TimerCommand : AppCommand
{
    protected readonly Option<string?> DataFileNameOption = new("--df", "--DataFileName")
    {
        Description = "The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)",
    };

    protected readonly Option<bool> VerboseOutputOption = new("-v", "--VerboseOutput")
    {
        Description = "Show more of what is being done",
    };

    protected TimerCommand(string name, string description)
        : base(name, description)
    {
        Add(DataFileNameOption);
        Add(VerboseOutputOption);
    }

    /// <summary>
    /// The timer store the command works on. The Spectre version is a <c>Store</c> property on the settings
    /// class; here the values come from the <see cref="ParseResult"/>, so it has to be a method taking one.
    /// </summary>
    protected TimerStore StoreFrom(ParseResult parseResult)
    {
        var dataFileName = parseResult.GetValue(DataFileNameOption);

        return new TimerStore(string.IsNullOrWhiteSpace(dataFileName) ? TimerStore.DefaultPath : Path.GetFullPath(dataFileName));
    }

    protected bool IsVerbose(ParseResult parseResult) => parseResult.GetValue(VerboseOutputOption);
}

/// <summary>A command that works on one timer, named by its first argument.</summary>
/// <remarks>
/// <c>Name</c> is taken - it is <see cref="Symbol.Name"/>, the command's own name - so the argument holding
/// the Stopwatch name has to be called something else.
/// </remarks>
public abstract class NamedTimerCommand : TimerCommand
{
    protected readonly Argument<string> TimerNameArgument = new("name")
    {
        Description = "The name of the Stopwatch - anything that makes sense in the output (not case sensitive)",
    };

    protected NamedTimerCommand(string name, string description)
        : base(name, description)
    {
        Add(TimerNameArgument);
    }

    protected string TimerNameFrom(ParseResult parseResult) => parseResult.GetRequiredValue(TimerNameArgument);
}
