using System.Reflection;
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

        //config.Settings.HelpProviderStyles = null;

        // Spectre's command app holds on to the first console it sees, so hand it the current one explicitly (the same
        // console it would use anyway, but this follows a changed AnsiConsole.Console - as tests do) - unless the
        // caller has already chosen one
        config.Settings.Console ??= AnsiConsole.Console;

        config.SetApplicationName(GetDisplayName());
        config.SetApplicationVersion(GetApplicationVersion());
        config.PropagateExceptions();
        config.ValidateExamples();
        config.UseStrictParsing();
        config.CaseSensitivity(CaseSensitivity.All);
        config.SetHelpProvider(new CommonHelpProvider(config.Settings));
    }

    private static readonly List<(string Name, Type CommandType, string[] Aliases)> RegisteredCommands = [];

    /// <summary>
    /// Records a named command, and any aliases it can also be invoked by, so
    /// <see cref="ExpandArguments(string[])"/> knows about it. Called by <c>AddCustomCommandWithExtensions</c>.
    /// </summary>
    public static void RegisterCommand(string name, Type commandType, string[]? aliases = null)
    {
        RegisteredCommands.RemoveAll(c => c.Name == name);
        RegisteredCommands.Add((name, commandType, aliases ?? []));
    }

    /// <summary>
    /// Expands the arguments of a multi-command app with those from its <c>.options</c> files.
    /// Call after the commands have been configured and before running the app.
    /// </summary>
    public static string[] ExpandArguments(string[] args)
    {
        var schemas = RegisteredCommands
            .Select(c => CommandArgumentSchema.ForCommandType(c.Name, c.CommandType, c.Aliases))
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
        var assembly = GetDescribedAssembly();

        var version = assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? assembly?.GetName().Version?.ToString()
                      ?? string.Empty;

        var metadataIndex = version.IndexOf('+');

        return metadataIndex >= 0 ? version[..metadataIndex] : version;
    }

    /// <summary>
    /// The assembly the help and version output describe (its name, description, copyright and version).
    /// This is the entry assembly, unless set otherwise - which tests do, as their entry assembly is the test project.
    /// </summary>
    public static Assembly? DescribedAssembly { get; set; }

    private static Assembly? GetDescribedAssembly() => DescribedAssembly ?? Assembly.GetEntryAssembly();

    /// <summary>The name of the app, as shown in help and usage text.</summary>
    public static string GetDisplayName()
    {
        return GetDescribedAssembly()?.GetName().Name ?? GetApplicationName();
    }

    /// <summary>The description of the app (from the project's <c>Description</c>), if it has one.</summary>
    public static string? GetApplicationDescription()
    {
        return GetDescribedAssembly()?.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;
    }

    /// <summary>The copyright text of the app (from the project's <c>Copyright</c>), if it has any.</summary>
    public static string? GetApplicationCopyright()
    {
        return GetDescribedAssembly()?.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
    }

    /// <summary>The name used to find the app's <c>.options</c> files - always that of the entry assembly / process.</summary>
    public static string GetApplicationName()
    {
        return Assembly.GetEntryAssembly()?.GetName().Name
               ?? Path.GetFileNameWithoutExtension(Environment.ProcessPath)
               ?? string.Empty;
    }

    private static ArgumentsFileExpander CreateExpander() => new(GetApplicationName());

    public static void DisplayError(string text)
    {
        // The text is a message, not markup - it may well contain "[" (e.g. a list of valid values)
        AnsiConsole.MarkupLine($"[red]ERROR[/]: [yellow]{text.EscapeMarkup()}[/]");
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
