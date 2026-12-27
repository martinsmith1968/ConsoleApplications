using System.CommandLine;
using System.CommandLine.Invocation;

namespace SystemCommandLine.Spike.Common;

/// <summary>
/// Prints the version the way the apps do - "4.1.0.0-dev", without the "+commit" build metadata that the
/// built-in version option includes.
/// </summary>
/// <remarks>
/// <see cref="VersionOption"/> is sealed, but its <c>Action</c> is settable, so the option itself is kept
/// (with its aliases and help text) and only what it prints is replaced. DotMake had no such seam - its
/// <c>--version</c> prints the full informational version.
/// </remarks>
public sealed class AppVersionAction : SynchronousCommandLineAction
{
    /// <inheritdoc />
    public override int Invoke(ParseResult parseResult)
    {
        parseResult.InvocationConfiguration.Output.WriteLine(AppInfo.Version);

        return 0;
    }
}
