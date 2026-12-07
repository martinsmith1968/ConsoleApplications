using System.Reflection;
using DNX.Extensions.Assemblies;
using DNX.Extensions.Strings;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.CommandLine;

public class CommonCommandApp
{
    public static void Configure(IConfigurator config)
    {
        var assemblyInfo = AssemblyDetails.ForEntryPoint();

        //config.Settings.HelpProviderStyles = null;

        config.SetApplicationName(assemblyInfo.Name);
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
