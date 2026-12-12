using System.Text;
using ConsoleApplications.Common.CommandLine;
using Spectre.Console;

namespace ConsoleApplications.Tests.Common;

/// <summary>
/// Base class for tests that run an app's <c>Program.Main</c> and check what it writes.
/// </summary>
/// <remarks>
/// Output is captured both from <see cref="Console"/> and from Spectre's <see cref="AnsiConsole"/> (which is a
/// process wide singleton that would otherwise keep writing to the first test's console), as plain text - no
/// colours or control codes - so snapshots are the same wherever the tests run.
///
/// Console output is global state, so keep all of a test project's tests that derive from this in a single class
/// (xunit runs separate classes in parallel).
/// </remarks>
public abstract class BaseOutputTest
{
    protected readonly StringBuilder OutputText = new();
    protected readonly StringWriter OutputWriter;
    protected readonly StringBuilder ErrorText = new();
    protected readonly StringWriter ErrorWriter;

    /// <param name="appType">
    /// Any type in the app being tested (e.g. <c>typeof(Program)</c>). The help and version output describe the
    /// entry assembly, which in a test run is the test project, so this says to describe the app instead.
    /// </param>
    protected BaseOutputTest(Type? appType = null)
    {
        OutputWriter = new StringWriter(OutputText);
        ErrorWriter = new StringWriter(ErrorText);

        Console.SetOut(OutputWriter);
        Console.SetError(ErrorWriter);

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(OutputWriter),
        });
        console.Profile.Width = CommonCommandApp.RedirectedOutputWidth;

        AnsiConsole.Console = console;

        if (appType is not null)
            CommonCommandApp.DescribedAssembly = appType.Assembly;
    }

    /// <summary>
    /// The captured output, with the things that change from build to build, year to year or machine to machine (the
    /// version, the year in the copyright line, and the user's profile folder) replaced by placeholders, so help text
    /// and the like can be snapshotted.
    /// </summary>
    protected string NormalisedOutput => Normalise(OutputText.ToString());

    protected static string Normalise(string text)
    {
        var version = CommonCommandApp.GetApplicationVersion();

        if (version.Length > 0)
            text = text.Replace(version, "{VERSION}");

        text = text.Replace($"-{DateTime.Now.Year}", "-{YEAR}");

        // The user's profile folder is different on every machine
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (userProfile.Length > 0)
            text = text.Replace(userProfile, "{USERPROFILE}", StringComparison.OrdinalIgnoreCase);

        return text;
    }
}
