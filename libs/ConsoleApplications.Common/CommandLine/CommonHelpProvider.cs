using System.Reflection;
using ConsoleApplications.Common.Attributes;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using Spectre.Console.Cli.Help;
using Spectre.Console.Rendering;

namespace ConsoleApplications.Common.CommandLine;

public class CommonHelpProvider : HelpProvider
{
    private readonly HelpProviderStyle? _helpProviderStyles;

    public CommonHelpProvider(ICommandAppSettings settings)
        : base(settings)
    {
        _helpProviderStyles = settings.HelpProviderStyles;
    }

    /// <summary>
    /// How far every help section is indented. Spectre's own help provider hard codes 4 (through its internal
    /// <c>Composer.Tab()</c>), so <see cref="GetUsage"/> and <see cref="GetExamples"/> re-indent what it writes
    /// to keep the sections written here and the ones inherited from it in agreement.
    /// </summary>
    public const int IndentSize = 2;

    /// <summary>The indent Spectre's own help provider writes, which <see cref="IndentSize"/> replaces.</summary>
    private const int SpectreIndentSize = 4;

    /// <summary>The gap between the first column of a help grid and the next.</summary>
    private const int ColumnGap = 4;

    /// <summary>The spaces every hand-written help line is prefixed with.</summary>
    private static readonly string Indent = new(' ', IndentSize);

    /// <summary>A help grid's first column: indented by <see cref="IndentSize"/>, then a <see cref="ColumnGap"/> gap.</summary>
    private static GridColumn IndentedColumn() =>
        new() { Padding = new Padding(IndentSize, 0, ColumnGap, 0), NoWrap = true };

    /// <summary>
    /// The usage section, re-indented from Spectre's 4 spaces to <see cref="IndentSize"/>. Its own logic is
    /// left alone - only the leading whitespace of each rendered line changes.
    /// </summary>
    public override IEnumerable<IRenderable> GetUsage(ICommandModel model, ICommandInfo? command)
        => Reindent(base.GetUsage(model, command));

    /// <summary>The examples section, re-indented the same way as <see cref="GetUsage"/>.</summary>
    public override IEnumerable<IRenderable> GetExamples(ICommandModel model, ICommandInfo? command)
        => Reindent(base.GetExamples(model, command));

    private static IEnumerable<IRenderable> Reindent(IEnumerable<IRenderable> section)
    {
        var renderables = section.ToList();

        return renderables.Count == 0
            ? renderables
            : [new ReindentRenderable(renderables, SpectreIndentSize, IndentSize)];
    }

    /// <summary>
    /// Gets the header for the help information.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    /// <remarks>
    /// See : https://spectreconsole.net/appendix/colors
    /// </remarks>
    public override IEnumerable<IRenderable> GetHeader(ICommandModel model, ICommandInfo? command)
    {
        var header = new List<IRenderable>
        {
            new Markup($"[Yellow]{CommonCommandApp.GetDisplayName()}[/] v[dodgerblue1]{CommonCommandApp.GetApplicationVersion().EscapeMarkup()}[/] - {CommonCommandApp.GetApplicationDescription()}"), Text.NewLine,
        };

        var copyright = FormatCopyright(CommonCommandApp.GetApplicationCopyright());
        if (copyright is not null)
        {
            header.Add(new Markup($"[grey]{copyright.EscapeMarkup()}[/]"));
            header.Add(Text.NewLine);
        }

        header.Add(Text.NewLine);

        return header;
    }

    /// <summary>
    /// The copyright text, or null if there isn't any. The text normally already starts with "Copyright ©"
    /// (as the project's Copyright property does), so only add that prefix if it doesn't.
    /// </summary>
    private static string? FormatCopyright(string? copyright)
    {
        var text = ReplaceDynamicTextValues(copyright)?.Trim();

        if (string.IsNullOrEmpty(text))
            return null;

        return text.StartsWith("Copyright", StringComparison.OrdinalIgnoreCase) || text.StartsWith('©')
            ? text
            : $"Copyright © {text}";
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="model"></param>
    /// <param name="command"></param>
    /// <returns></returns>
    /// <remarks>
    /// Cloned from SpectreConsole and reordered
    /// </remarks>
    public override IEnumerable<IRenderable> Write(ICommandModel model, ICommandInfo? command)
    {
        // return base.Write(model, command);

        var result = new List<IRenderable>();

        result.AddRange(GetHeader(model, command));
        result.AddRange(GetDescription(model, command));
        result.AddRange(GetUsage(model, command));
        result.AddRange(GetCommands(model, command));
        result.AddRange(GetArguments(model, command));
        result.AddRange(GetOptions(model, command));
        result.AddRange(GetValues(model, command));
        result.AddRange(GetExamples(model, command));
        result.AddRange(GetFooter(model, command));

        return result;
    }

    /// <summary>
    /// The values of any parameter with too many of them to list inline (see
    /// <see cref="MaxInlineValuesLength"/>), in a section of its own so the parameter's description stays readable.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    public virtual IEnumerable<IRenderable> GetValues(ICommandModel model, ICommandInfo? command)
    {
        var parameters = new List<(string Name, string[] Values)>();

        foreach (var argument in GetArgumentParameters(command))
        {
            parameters.Add((FormatArgumentName(argument), GetEnumValues(GetParameterType(argument))));
        }

        foreach (var option in command?.Parameters.OfType<ICommandOption>().Where(o => !o.IsHidden) ?? [])
        {
            var name = option.LongNames.Select(l => $"--{l}")
                .Concat(option.ShortNames.Select(s => $"-{s}"))
                .FirstOrDefault();

            if (name is not null)
                parameters.Add((name, GetEnumValues(GetParameterType(option))));
        }

        // Only the parameters whose values aren't already shown inline against their description
        var rows = parameters.Where(p => p.Values.Length > 0 && !ShowValuesInline(p.Values)).ToList();
        if (rows.Count == 0)
            return [];

        var grid = new Grid();
        grid.AddColumn(IndentedColumn());
        grid.AddColumn(new GridColumn { Padding = new Padding(0, 0) });

        foreach (var row in rows)
        {
            grid.AddRow(
                new Markup(row.Name.EscapeMarkup()),
                new Markup(FormatValues(row.Values).EscapeMarkup()));
        }

        return
        [
            Text.NewLine,
            new Markup("VALUES:", _helpProviderStyles?.Options?.Header ?? Style.Plain),
            Text.NewLine,
            new TrimTrailingWhitespaceRenderable(grid),
        ];
    }

    /// <summary>
    /// Gets the commands section of the help information.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    /// <remarks>
    /// Cloned from Spectre.Console's own <see cref="HelpProvider"/>, because its version only ever shows a
    /// command's <see cref="ICommandInfo.Name"/> - any aliases (e.g. "mon" for "month") are silently dropped
    /// from the rendered help, even though they still work as real arguments, leaving them undiscoverable.
    /// This override lists every name a command answers to, as <see cref="GetOptions"/> does for options.
    /// </remarks>
    public override IEnumerable<IRenderable> GetCommands(ICommandModel model, ICommandInfo? command)
    {
        var container = command ?? (ICommandContainer)model;

        // A default command's own help still lists the app's other commands, not its (nonexistent) children
        if (command?.IsDefaultCommand == true)
            container = model;

        var commands = container.Commands.Where(c => !c.IsHidden).ToList();
        if (commands.Count == 0)
            return [];

        var childStyle = _helpProviderStyles?.Commands?.ChildCommand ?? Style.Plain;
        var argumentStyle = _helpProviderStyles?.Commands?.RequiredArgument ?? Style.Plain;

        var grid = new Grid();
        grid.AddColumn(IndentedColumn());
        grid.AddColumn(new GridColumn { Padding = new Padding(0, 0) });

        foreach (var child in commands)
        {
            var names = string.Join(", ", new[] { child.Name }.Concat(GetAliases(child)));

            var arguments = GetArgumentParameters(child)
                .Where(a => a.IsRequired)
                .Select(a => $" [{argumentStyle.ToMarkup()}]{FormatArgumentName(a).EscapeMarkup()}[/]");

            grid.AddRow(
                new Markup($"[{childStyle.ToMarkup()}]{names.EscapeMarkup()}[/]{string.Concat(arguments)}"),
                new Markup(NormalizeDescription(child.Description)));
        }

        return
        [
            Text.NewLine,
            new Markup("COMMANDS:", _helpProviderStyles?.Commands?.Header ?? Style.Plain),
            Text.NewLine,
            new TrimTrailingWhitespaceRenderable(grid),
        ];
    }

    /// <summary>
    /// The aliases of a command, from <see cref="ICustomCommand.GetAliases"/>. Read through the command's type
    /// rather than Spectre's metadata, as <see cref="ICommandInfo"/> doesn't expose the aliases it was configured
    /// with - see <see cref="GetFooter"/> for why the type is reached by reflection.
    /// </summary>
    private static string[] GetAliases(ICommandInfo command)
        => InvokeCustomCommandMember<string[]>(command, nameof(ICustomCommand.GetAliases)) ?? [];

    /// <summary>
    /// Gets the arguments section of the help information.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    /// <remarks>
    /// Cloned from Spectre.Console's own <see cref="HelpProvider"/>, which shows nothing but an argument's name
    /// and description - so an argument of an enum type gave no hint of what it accepts, even though
    /// <see cref="GetOptions"/> has always listed the values of an enum option.
    /// </remarks>
    public override IEnumerable<IRenderable> GetArguments(ICommandModel model, ICommandInfo? command)
    {
        var arguments = GetArgumentParameters(command);
        if (arguments.Length == 0)
            return [];

        var requiredStyle = _helpProviderStyles?.Arguments?.RequiredArgument ?? Style.Plain;
        var optionalStyle = _helpProviderStyles?.Arguments?.OptionalArgument ?? Style.Plain;

        var grid = new Grid();
        grid.AddColumn(IndentedColumn());
        grid.AddColumn(new GridColumn { Padding = new Padding(0, 0) });

        foreach (var argument in arguments)
        {
            var style = argument.IsRequired ? requiredStyle : optionalStyle;

            grid.AddRow(
                new Markup($"[{style.ToMarkup()}]{FormatArgumentName(argument).EscapeMarkup()}[/]"),
                new Markup(NormalizeDescription(AppendEnumValues(argument.Description, GetParameterType(argument)))));
        }

        return
        [
            Text.NewLine,
            new Markup("ARGUMENTS:", _helpProviderStyles?.Arguments?.Header ?? Style.Plain),
            Text.NewLine,
            new TrimTrailingWhitespaceRenderable(grid),
        ];
    }

    /// <summary>The positional arguments of a command, in the order they are given on the command line.</summary>
    private static ICommandArgument[] GetArgumentParameters(ICommandInfo? command)
    {
        return command is null
            ? []
            : [.. command.Parameters.OfType<ICommandArgument>().Where(a => !a.IsHidden).OrderBy(a => a.Position)];
    }

    /// <summary>An argument as it is written on the command line - <c>&lt;required&gt;</c> or <c>[optional]</c>.</summary>
    private static string FormatArgumentName(ICommandArgument argument)
        => argument.IsRequired ? $"<{argument.Value}>" : $"[{argument.Value}]";

    /// <summary>
    /// Gets the options section of the help information.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    /// <remarks>
    /// Cloned from Spectre.Console's own <see cref="HelpProvider"/>, because its version only ever shows the
    /// first short name and first long name of an option (<c>ShortNames.FirstOrDefault()</c> /
    /// <c>LongNames.FirstOrDefault()</c>) - any further aliases (e.g. "--ef|--events-file") are silently
    /// dropped from the rendered help, even though they still work as real arguments. This override lists
    /// every alias instead.
    /// </remarks>
    public override IEnumerable<IRenderable> GetOptions(ICommandModel model, ICommandInfo? command)
    {
        var rows = GetOptionRows(model, command);
        if (rows.Count == 0)
            return [];

        var showDefaults = ShowOptionDefaultValues && rows.Any(r => r.DefaultValue is not null);

        var grid = new Grid();
        grid.AddColumn(IndentedColumn());
        if (showDefaults)
            grid.AddColumn(new GridColumn { Padding = new Padding(0, 0, 4, 0) });
        grid.AddColumn(new GridColumn { Padding = new Padding(0, 0) });

        if (showDefaults)
        {
            var defaultValueHeaderStyle = _helpProviderStyles?.Options?.DefaultValueHeader ?? Style.Plain;

            grid.AddRow(new Markup(" "), new Markup("DEFAULT", defaultValueHeaderStyle), new Markup(" "));
        }

        foreach (var row in rows)
        {
            var cells = new List<IRenderable> { new Markup(BuildOptionNamesMarkup(row)) };

            if (showDefaults)
                cells.Add(BuildDefaultValueMarkup(row.DefaultValue));

            var description = row.Description;
            if (row.IsRequired)
            {
                description = string.IsNullOrWhiteSpace(description)
                    ? "[i]Required[/]"
                    : description.TrimEnd('.') + ". [i]Required[/]";
            }

            cells.Add(new Markup(NormalizeDescription(description)));

            grid.AddRow(cells.ToArray());
        }

        return
        [
            Text.NewLine,
            new Markup("OPTIONS:", _helpProviderStyles?.Options?.Header ?? Style.Plain),
            Text.NewLine,
            new TrimTrailingWhitespaceRenderable(grid),
        ];
    }

    /// <summary>A single row in the options help table - every alias, not just the first of each kind.</summary>
    private sealed record OptionRow(
        IReadOnlyList<string> ShortNames,
        IReadOnlyList<string> LongNames,
        string? ValueName,
        bool IsFlag,
        bool ValueIsOptional,
        bool IsRequired,
        string? Description,
        object? DefaultValue);

    /// <summary>
    /// Builds the option rows in display order: the command's own options first, then the common
    /// <c>--ignore-*-arguments-file</c> options, then the built-in help / version options last.
    /// </summary>
    private static IReadOnlyList<OptionRow> GetOptionRows(ICommandModel model, ICommandInfo? command)
    {
        string[] commonOptionNames =
        [
            CommonCommandSettings.IgnoreDefaultArgumentsFileOptionName,
            CommonCommandSettings.IgnoreLocalArgumentsFileOptionName,
        ];

        var userRows = new List<OptionRow>();
        var commonRows = new List<OptionRow>();

        if (command is not null)
        {
            foreach (var option in command.Parameters.OfType<ICommandOption>().Where(o => !o.IsHidden))
            {
                var defaultValue = option.IsFlag && option.DefaultValue?.Value is false
                    ? null
                    : option.DefaultValue?.Value;

                var shortNames = option.ShortNames.Concat(GetExtraShortNames(option)).ToList();

                var row = new OptionRow(shortNames, option.LongNames, option.ValueName, option.IsFlag, option.ValueIsOptional, option.IsRequired, AppendEnumValues(option.Description, GetParameterType(option)), defaultValue);

                var isCommon = option.LongNames.Any(n => commonOptionNames.Contains(n, StringComparer.Ordinal));

                (isCommon ? commonRows : userRows).Add(row);
            }
        }

        var builtInRows = new List<OptionRow>
        {
            new(["h", "?"], ["help"], null, false, false, false, "Prints help information", null),
        };

        if (command?.Parent is null && (command is null || !command.IsBranch) && (command is null || command.IsDefaultCommand))
        {
            var hasVersionOption = command?.Parameters.OfType<ICommandOption>()
                .Any(o => o.ShortNames.Any(v => v.Equals("v", StringComparison.OrdinalIgnoreCase))
                          || o.LongNames.Any(v => v.Equals("version", StringComparison.OrdinalIgnoreCase))) ?? false;

            if (!hasVersionOption && model.ApplicationVersion is not null)
                builtInRows.Add(new OptionRow([CommonCommandSettings.VersionShortName], ["version"], null, false, false, false, "Prints version information", null));
        }

        return [.. userRows, .. commonRows, .. builtInRows];
    }

    /// <summary>
    /// The type of a parameter's value. Spectre's help model (<see cref="ICommandParameter"/>) doesn't say, but the objects behind it
    /// are also <see cref="ICommandParameterInfo"/>, which does; falls back to the type of the default value.
    /// </summary>
    private static Type? GetParameterType(ICommandParameter parameter)
        => (parameter as ICommandParameterInfo)?.ParameterType
           ?? parameter.DefaultValue?.Value?.GetType();

    /// <summary>
    /// The values a parameter accepts, if its type is an enum (or an array of them, for a parameter that can be
    /// given more than once) - otherwise empty.
    /// </summary>
    private static string[] GetEnumValues(Type? parameterType)
    {
        var type = parameterType is null ? null : Nullable.GetUnderlyingType(parameterType) ?? parameterType;
        if (type is { IsArray: true })
            type = type.GetElementType();

        if (type is not { IsEnum: true })
            return [];

        // "Unknown" is a sentinel (value 0), not something to pass on the command line
        return [.. Enum.GetNames(type).Where(n => n != "Unknown").Select(n => WithAlternateSpellings(type, n))];
    }

    /// <summary>The member's name, followed by any <see cref="AlternateSpellingAttribute"/> it is also accepted as: <c>Centre (or Center)</c>.</summary>
    private static string WithAlternateSpellings(Type enumType, string name)
    {
        var alternates = enumType.GetField(name)?
            .GetCustomAttributes(typeof(AlternateSpellingAttribute), false)
            .Cast<AlternateSpellingAttribute>()
            .Select(a => a.Spelling)
            .ToArray() ?? [];

        return alternates.Length == 0 ? name : $"{name} (or {string.Join(", ", alternates)})";
    }

    /// <summary>
    /// A value list longer than this is shown in the VALUES section instead of inline, where it would bury the
    /// parameter's own description (<see cref="Environment.SpecialFolder"/>, say, runs to 47 values and 657
    /// characters). Sized to leave the lists already shown inline - the longest is 70 characters - where they are.
    /// </summary>
    private const int MaxInlineValuesLength = 120;

    private static string FormatValues(IEnumerable<string> values) => string.Join(", ", values);

    /// <summary>Whether a parameter's values are short enough to read inline, appended to its description.</summary>
    private static bool ShowValuesInline(string[] values)
        => values.Length > 0 && FormatValues(values).Length <= MaxInlineValuesLength;

    /// <summary>
    /// Appends the available values to the description of a parameter whose type is an enum - unless there are
    /// too many to read inline, in which case <see cref="GetValues"/> lists them in a section of their own.
    /// </summary>
    private static string? AppendEnumValues(string? description, Type? parameterType)
    {
        var names = GetEnumValues(parameterType);

        if (!ShowValuesInline(names))
            return description;

        var values = $"Values: {FormatValues(names)}";

        return string.IsNullOrWhiteSpace(description)
            ? values
            : $"{description.TrimEnd('.')}. {values}";
    }

    /// <summary>The <c>-@</c> / <c>-$</c> aliases are handled by <see cref="ArgumentsFileExpander"/>, not Spectre, so are added here for display.</summary>
    private static IEnumerable<string> GetExtraShortNames(ICommandOption option)
    {
        if (option.LongNames.Contains(CommonCommandSettings.IgnoreDefaultArgumentsFileOptionName))
            yield return CommonCommandSettings.IgnoreDefaultArgumentsFileShortName;

        if (option.LongNames.Contains(CommonCommandSettings.IgnoreLocalArgumentsFileOptionName))
            yield return CommonCommandSettings.IgnoreLocalArgumentsFileShortName;
    }

    private string BuildOptionNamesMarkup(OptionRow row)
    {
        var names = string.Join(", ", row.ShortNames.Select(s => $"-{s}").Concat(row.LongNames.Select(l => $"--{l}")));

        // A flag can be switched on or off with a + or - suffix (see ArgumentsFileExpander)
        if (row.IsFlag)
            return $"{names} +/-";

        if (row.ValueName is null)
            return names;

        var valueStyle = row.ValueIsOptional
            ? _helpProviderStyles?.Options?.OptionalOptionValue ?? Style.Plain
            : _helpProviderStyles?.Options?.RequiredOptionValue ?? Style.Plain;

        var valueText = row.ValueIsOptional ? $"[{row.ValueName}]" : $"<{row.ValueName}>";

        return $"{names} [{valueStyle.ToMarkup()}]{valueText.EscapeMarkup()}[/]";
    }

    private Markup BuildDefaultValueMarkup(object? defaultValue)
    {
        var style = _helpProviderStyles?.Options?.DefaultValue ?? Style.Plain;

        switch (defaultValue)
        {
            case null:
            case string { Length: 0 }:
                return new Markup(" ");
            case Array { Length: 0 }:
                return new Markup(" ");
            case Array array:
                var joined = string.Join(", ", array.Cast<object>().Select(o => (o.ToString() ?? string.Empty).EscapeMarkup()));
                return new Markup(joined, style);
            default:
                return new Markup((defaultValue.ToString() ?? string.Empty).EscapeMarkup(), style);
        }
    }

    private string NormalizeDescription(string? description)
    {
        if (description is null)
            return " ";

        return TrimTrailingPeriod ? description.TrimEnd('.') : description;
    }

    /// <summary>
    /// Gets the footer for the help information, including any notes contributed by an <see cref="ICustomCommand"/>.
    /// </summary>
    /// <param name="model">The command model to write help for.</param>
    /// <param name="command">The command for which to write help information (optional).</param>
    /// <returns>
    /// An enumerable collection of <see cref="T:Spectre.Console.Rendering.IRenderable" /> objects.
    /// </returns>
    /// <remarks>
    /// <paramref name="command"/> is Spectre's own internal, sealed <c>CommandInfo</c> metadata object, not the
    /// <see cref="ICommand"/> instance that gets executed - so it can't be pattern-matched against
    /// <see cref="ICustomCommand"/> directly. Its <c>CommandType</c> property is public, so it's read via
    /// reflection (without naming the internal declaring type), and <see cref="ICustomCommand.GetNotes"/> -
    /// itself a static interface member - is likewise invoked via reflection rather than an instance.
    /// </remarks>
    public override IEnumerable<IRenderable> GetFooter(ICommandModel model, ICommandInfo? command)
    {
        var result = new List<IRenderable>();

        var notes = GetNotes(command);
        if (notes.Length > 0)
        {
            // No dedicated "Notes" slot exists on HelpProviderStyle, so this borrows the Options
            // header style, honouring whatever style the app (or its HelpProviderStyles) configured.
            var headerStyle = _helpProviderStyles?.Options?.Header ?? Style.Plain;

            result.Add(Text.NewLine);
            result.Add(new Markup("NOTES:", headerStyle));
            result.Add(Text.NewLine);

            foreach (var note in notes)
            {
                result.Add(new Markup($"{Indent}{note.EscapeMarkup()}"));
                result.Add(Text.NewLine);
            }
        }

        var target = command ?? model.DefaultCommand;
        if (target is not null && !target.IsBranch)
        {
            var headerStyle = _helpProviderStyles?.Options?.Header ?? Style.Plain;
            var fileName = ArgumentsFileExpander.GetFileName(CommonCommandApp.GetDisplayName(), target.IsDefaultCommand ? null : target.Name);

            result.Add(Text.NewLine);
            result.Add(new Markup("OPTIONS FILES:", headerStyle));
            result.Add(Text.NewLine);
            result.Add(new Markup($"{Indent}Defaults can be set in {fileName.EscapeMarkup()}, read from the application folder,"));
            result.Add(Text.NewLine);
            result.Add(new Markup($"{Indent}then your home folder, then the current folder. Later values override earlier ones,"));
            result.Add(Text.NewLine);
            result.Add(new Markup($"{Indent}and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @)."));
            result.Add(Text.NewLine);
        }

        result.AddRange(base.GetFooter(model, command));

        return result;
    }

    private static string[] GetNotes(ICommandInfo? command)
        => InvokeCustomCommandMember<string[]>(command, nameof(ICustomCommand.GetNotes)) ?? [];

    /// <summary>
    /// Invokes a static <see cref="ICustomCommand"/> member on the type behind a Spectre command, or returns
    /// <c>null</c> if the command isn't an <see cref="ICustomCommand"/> (or anything at all goes wrong - help
    /// text is never worth failing a run over).
    /// </summary>
    private static T? InvokeCustomCommandMember<T>(ICommandInfo? command, string name)
        where T : class
    {
        try
        {
            if (command?.GetType()
                    .GetProperty("CommandType", BindingFlags.Public | BindingFlags.Instance)?
                    .GetValue(command) is not Type commandType
                || !typeof(ICustomCommand).IsAssignableFrom(commandType))
            {
                return null;
            }

            var member = commandType.GetMethod(name, BindingFlags.Public | BindingFlags.Static);

            return member?.Invoke(null, null) as T;
        }
        catch
        {
            return null;
        }
    }

    private static string? ReplaceDynamicTextValues(string? text)
    {
        if (text == null)
            return text;

        var format = text
                .Replace("{Now", "{0")
                .Replace("{UtcNow", "{1")
            ;

        return string.Format(
                format,
                DateTime.Now,
                DateTime.UtcNow
            );
    }
}
