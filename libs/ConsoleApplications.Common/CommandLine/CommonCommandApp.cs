using System.Reflection;
using DNX.Extensions.Assemblies;
using DNX.Extensions.Strings;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.CommandLine;

public class CommonCommandApp
{
    /// <summary>
    /// The width to wrap output at when it is redirected (e.g. to a file or pipe), when the real console
    /// width isn't known - Spectre would otherwise wrap everything at 80 characters.
    /// </summary>
    public const int RedirectedOutputWidth = 200;

    public static void Configure(IConfigurator config)
    {
        if (Console.IsOutputRedirected && AnsiConsole.Profile.Width < RedirectedOutputWidth)
            AnsiConsole.Profile.Width = RedirectedOutputWidth;

        var assemblyInfo = AssemblyDetails.ForEntryPoint();

        //config.Settings.HelpProviderStyles = null;

        config.SetApplicationName(assemblyInfo.Name);
        config.SetApplicationVersion(GetApplicationVersion());
        config.PropagateExceptions();
        config.ValidateExamples();
        config.UseStrictParsing();
        config.CaseSensitivity(CaseSensitivity.All);
        config.SetHelpProvider(new CommonHelpProvider(config.Settings));
    }

    private static readonly List<(string Name, Type CommandType)> RegisteredCommands = [];

    /// <summary>
    /// Records a named command so <see cref="ExpandArguments(string[])"/> knows about it.
    /// Called by <c>AddCustomCommandWithExtensions</c>.
    /// </summary>
    public static void RegisterCommand(string name, Type commandType)
    {
        RegisteredCommands.RemoveAll(c => c.Name == name);
        RegisteredCommands.Add((name, commandType));
    }

    /// <summary>
    /// Expands the arguments of a multi-command app with those from its <c>.options</c> files.
    /// Call after the commands have been configured and before running the app.
    /// </summary>
    public static string[] ExpandArguments(string[] args)
    {
        var schemas = RegisteredCommands
            .Select(c => CommandArgumentSchema.ForCommandType(c.Name, c.CommandType))
            .ToList();

        return CreateExpander().Expand(args, schemas);
    }

    /// <summary>
    /// Expands the arguments of a single-command app with those from its <c>.options</c> files.
    /// </summary>
    public static string[] ExpandArguments<TCommand>(string[] args)
        where TCommand : class, ICommand
    {
        return CreateExpander().Expand(args, [CommandArgumentSchema.ForCommandType(null, typeof(TCommand))]);
    }

    /// <summary>
    /// The version to show - the full <c>Version</c> the app was built with (e.g. "4.0.0.0-dev"), without any
    /// "+commit" build metadata suffix.
    /// </summary>
    public static string GetApplicationVersion()
    {
        var assembly = Assembly.GetEntryAssembly();

        var version = assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? assembly?.GetName().Version?.ToString()
                      ?? string.Empty;

        var metadataIndex = version.IndexOf('+');

        return metadataIndex >= 0 ? version[..metadataIndex] : version;
    }

    public static string GetApplicationName()
    {
        return Assembly.GetEntryAssembly()?.GetName().Name
               ?? Path.GetFileNameWithoutExtension(Environment.ProcessPath)
               ?? string.Empty;
    }

    private static ArgumentsFileExpander CreateExpander() => new(GetApplicationName());

    public static void DisplayError(string text)
    {
        AnsiConsole.MarkupLine($"[red]ERROR[/]: [yellow]{text}[/]");
    }

    public static void DisplayError(Exception ex, ExceptionFormats formats = ExceptionFormats.ShortenEverything)
    {
        AnsiConsole.WriteException(ex, formats);
    }

    public static string DeriveCommandName<T>()
    {
        return nameof(T).RemoveEndsWith(nameof(Command));
    }
}
