namespace ConsoleApplications.Common.CommandLine;

/// <summary>
/// Expands a command line with arguments read from <c>.options</c> files.
/// </summary>
/// <remarks>
/// Mirrors the options file handling of the C++ console applications. For an app called <c>App</c>
/// (and, for multi-command apps, a command called <c>cmd</c>) the following files are loaded, in order,
/// with later values overriding earlier ones:
/// <list type="number">
/// <item><description><c>App.options</c> / <c>App.cmd.options</c> in the folder the application runs from</description></item>
/// <item><description>The same file name in the user's home folder</description></item>
/// <item><description>The same file name in the current folder</description></item>
/// <item><description>The command line itself (which may include <c>@filename</c> arguments)</description></item>
/// </list>
/// The first two are the "default" files (skipped by <c>-@</c> / <c>--ignore-default-arguments-file</c>); the
/// last is the "local" file (skipped by <c>-$</c> / <c>--ignore-local-arguments-file</c>).
/// File format: one argument per line - either a positional value (quoted with <c>"</c> if it contains
/// whitespace), or an option name followed by whitespace and its value.
/// </remarks>
public sealed class ArgumentsFileExpander
{
    public const string FileExtension = "options";

    private static readonly string[] IgnoreDefaultNames = ["--" + CommonCommandSettings.IgnoreDefaultArgumentsFileOptionName, "-" + CommonCommandSettings.IgnoreDefaultArgumentsFileShortName];
    private static readonly string[] IgnoreLocalNames = ["--" + CommonCommandSettings.IgnoreLocalArgumentsFileOptionName, "-" + CommonCommandSettings.IgnoreLocalArgumentsFileShortName];
    private static readonly string[] HelpAndVersionNames = ["-h", "-?", "--help", "--version"];

    private readonly string _applicationName;
    private readonly string _executableDirectory;
    private readonly string _homeDirectory;
    private readonly string _currentDirectory;

    public ArgumentsFileExpander(
        string applicationName,
        string? executableDirectory = null,
        string? homeDirectory = null,
        string? currentDirectory = null)
    {
        _applicationName = applicationName;
        _executableDirectory = executableDirectory ?? AppContext.BaseDirectory;
        _homeDirectory = homeDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _currentDirectory = currentDirectory ?? Directory.GetCurrentDirectory();
    }

    public static string GetFileName(string applicationName, string? commandName)
    {
        return string.IsNullOrWhiteSpace(commandName)
            ? $"{applicationName}.{FileExtension}"
            : $"{applicationName}.{commandName}.{FileExtension}";
    }

    /// <summary>The candidate files, in the order they are loaded (existing or not).</summary>
    public IReadOnlyList<FileInfo> GetCandidateFiles(string? commandName, bool ignoreDefault = false, bool ignoreLocal = false)
    {
        var fileName = GetFileName(_applicationName, commandName);
        var files = new List<FileInfo>();

        void Add(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                return;

            var file = new FileInfo(Path.Combine(directory, fileName));
            if (!files.Any(f => string.Equals(f.FullName, file.FullName, StringComparison.OrdinalIgnoreCase)))
                files.Add(file);
        }

        if (!ignoreDefault)
        {
            Add(_executableDirectory);
            Add(_homeDirectory);
        }

        if (!ignoreLocal)
            Add(_currentDirectory);

        return files;
    }

    public string[] Expand(string[] args, IReadOnlyCollection<CommandArgumentSchema> commands)
    {
        args = args.Select(TranslateShortIgnoreOption).ToArray();

        // Spectre only recognises --version when it is the first argument (unlike --help, which works anywhere), so
        // if version is asked for anywhere on the command line, ask for nothing else - the other arguments are moot
        if (args.Contains("--version", StringComparer.Ordinal))
            return ["--version"];

        if (commands.Count == 0|| args.Any(a => HelpAndVersionNames.Contains(a, StringComparer.Ordinal)))
            return args;

        var commandLine = ExpandIncludes(args);

        // Work out which command (if any) the command line is for
        CommandArgumentSchema? schema;
        var commandIndex = -1;

        if (commands.FirstOrDefault(c => c.Name is null) is { } defaultSchema)
        {
            schema = defaultSchema;
        }
        else
        {
            commandIndex = Array.FindIndex(commandLine, t => !IsOption(t));
            schema = commandIndex < 0
                ? null
                : commands.FirstOrDefault(c => string.Equals(c.Name, commandLine[commandIndex], StringComparison.Ordinal));

            if (schema is null)
                return commandLine;
        }

        commandLine = ApplyFlagSuffixes(commandLine, schema);

        var ignoreDefault = commandLine.Any(t => IgnoreDefaultNames.Contains(t, StringComparer.Ordinal));
        var ignoreLocal = commandLine.Any(t => IgnoreLocalNames.Contains(t, StringComparer.Ordinal));

        // Load the files - options simply accumulate (the parser takes the last value of a repeated option),
        // positionals are overridden by position
        var fileOptions = new List<string>();
        var filePositionals = new List<string>();

        foreach (var file in GetCandidateFiles(schema.Name, ignoreDefault, ignoreLocal).Where(f => f.Exists))
        {
            var positionalIndex = 0;

            foreach (var entry in ParseLines(File.ReadAllLines(file.FullName), file.FullName))
            {
                if (entry.IsOption)
                {
                    fileOptions.AddRange(ApplyFlagSuffixes(entry.Tokens, schema));
                    continue;
                }

                if (positionalIndex < filePositionals.Count)
                    filePositionals[positionalIndex] = entry.Tokens[0];
                else
                    filePositionals.Add(entry.Tokens[0]);

                positionalIndex++;
            }
        }

        // Positionals on the command line take precedence over those from files, by position
        var commandLinePositionalCount = CountPositionals(commandLine, commandIndex, schema);

        var result = new List<string>();
        result.AddRange(commandLine.Take(commandIndex + 1));
        result.AddRange(fileOptions);
        result.AddRange(commandLine.Skip(commandIndex + 1));
        result.AddRange(filePositionals.Skip(commandLinePositionalCount));

        return result.ToArray();
    }

    /// <summary>
    /// Replaces any <c>@filename</c> arguments with the arguments read from that file.
    /// <c>@@value</c> is an escape for a literal argument <c>@value</c>.
    /// </summary>
    private string[] ExpandIncludes(string[] args)
    {
        var result = new List<string>();

        foreach (var arg in args)
        {
            if (arg.StartsWith("@@", StringComparison.Ordinal))
            {
                result.Add(arg[1..]);
                continue;
            }

            if (arg.Length <= 1 || arg[0] != '@')
            {
                result.Add(arg);
                continue;
            }

            var path = Path.GetFullPath(arg[1..], _currentDirectory);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Arguments file not found: {path}", path);

            result.AddRange(ParseLines(File.ReadAllLines(path), path).SelectMany(e => e.Tokens));
        }

        return result.ToArray();
    }

    private static int CountPositionals(string[] tokens, int commandIndex, CommandArgumentSchema schema)
    {
        var count = 0;

        for (var i = 0; i < tokens.Length; i++)
        {
            if (i == commandIndex)
                continue;

            var token = tokens[i];
            if (!IsOption(token))
            {
                count++;
                continue;
            }

            var hasInlineValue = token.IndexOfAny(['=', ':']) >= 0;
            var name = token.TrimStart('-');
            var takesValue = !hasInlineValue && !schema.FlagOptions.Contains(name);

            if (takesValue && i + 1 < tokens.Length && !IsOption(tokens[i + 1]))
                i++;
        }

        return count;
    }

    /// <summary>
    /// Flags can be switched on or off with a <c>+</c> / <c>-</c> suffix (e.g. <c>-u-</c> or <c>--show-header-</c>),
    /// which is translated to an explicit value (<c>-u=false</c>), as Spectre has no such syntax itself. This lets
    /// a command line switch off a flag that an arguments file (or its default) switched on.
    /// </summary>
    private static string[] ApplyFlagSuffixes(IEnumerable<string> tokens, CommandArgumentSchema schema)
    {
        return tokens.Select(token =>
        {
            if (token.Length < 3 || token[0] != '-' || token[^1] is not ('+' or '-') || token.IndexOfAny(['=', ':']) >= 0)
                return token;

            var name = token.TrimStart('-');
            name = name[..^1];

            return schema.FlagOptions.Contains(name)
                ? $"{token[..^1]}={(token[^1] == '+' ? "true" : "false")}"
                : token;
        }).ToArray();
    }

    /// <summary>Spectre can't define <c>-@</c> / <c>-$</c> itself, so they are mapped to the long option names (as is <c>-!</c>, for <c>--version</c>).</summary>
    private static string TranslateShortIgnoreOption(string token) => token switch
    {
        "-" + CommonCommandSettings.IgnoreDefaultArgumentsFileShortName => IgnoreDefaultNames[0],
        "-" + CommonCommandSettings.IgnoreLocalArgumentsFileShortName => IgnoreLocalNames[0],
        "-" + CommonCommandSettings.VersionShortName => "--version",
        _ => token
    };

    private static bool IsOption(string token)
    {
        return token.Length > 1 && token[0] == '-' && !char.IsDigit(token[1]);
    }

    private sealed record Entry(bool IsOption, string[] Tokens);

    /// <summary>
    /// Parses the lines of an arguments file. Includes are not supported inside files, so a line starting
    /// with <c>@</c> is an error; <c>@@value</c> is an escape for a literal <c>@value</c> positional.
    /// </summary>
    private static IEnumerable<Entry> ParseLines(IEnumerable<string> lines, string source)
    {
        var lineNumber = 0;

        foreach (var raw in lines)
        {
            lineNumber++;

            var line = raw.Trim();
            if (line.Length == 0)
                continue;

            if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                yield return new Entry(false, [Unquote(line[1..])]);
                continue;
            }

            if (line.Length > 1 && line[0] == '@')
            {
                throw new InvalidDataException(
                    $"Nested arguments file includes are not supported ({source}, line {lineNumber}: {line}). Use @@ for a literal @");
            }

            if (!IsOption(line))
            {
                yield return new Entry(false, [Unquote(line)]);
                continue;
            }

            var split = line.IndexOfAny([' ', '	']);
            yield return split < 0
                ? new Entry(true, [line])
                : new Entry(true, [line[..split], Unquote(line[(split + 1)..].Trim())]);
        }
    }

    private static string Unquote(string value)
    {
        return value.Length >= 2 && value[0] == '"' && value[^1] == '"'
            ? value[1..^1]
            : value;
    }
}
