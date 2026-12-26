using System.ComponentModel;
using System.Text;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using DNX.Extensions.Linq;
using DNX.Extensions.Strings;
using GUIDGenerator.Services;
using GUIDGenerator.Services.Converters;
using GUIDGenerator.Services.Converters.Interfaces;
using GUIDGenerator.Services.Generators;
using GUIDGenerator.Services.Generators.Interfaces;
using GUIDGenerator.Services.Types;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;
using TextCopy;

namespace GUIDGenerator.Commands;

[Description("Generates one or more GUID values")]
public sealed class GUIDGeneratorCommand : Command<GUIDGeneratorCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => CommonCommandApp.DeriveCommandName<GUIDGeneratorCommand>();

    public const string FORMAT_PLACEHOLDER_GUID_PREFIX = "{GUID";
    public const string FORMAT_PLACEHOLDER_INDEX_PREFIX = "{INDEX";

    public const string FORMAT_PLACEHOLDER_GUID = FORMAT_PLACEHOLDER_GUID_PREFIX + "}";
    public const string FORMAT_PLACEHOLDER_INDEX = FORMAT_PLACEHOLDER_INDEX_PREFIX + "}";

    public sealed class Settings : CommandSettings
    {
        [Description("How many GUID values to generate")]
        [CommandOption("-c|--Count")]
        [DefaultValue(1)]
        public int Count { get; set; }

        [Description("The text lines to use")]
        [CommandOption("-t|--Text")]
        public string[] Text { get; set; } = [];

        [Description("The GUID generation mode")]
        [CommandOption("-m|--Mode")]
        [DefaultValue(GUIDGenerationModeType.Standard)]
        public GUIDGenerationModeType Mode { get; set; }

        [Description("Convert the case of the generated GUID text")]
        [CommandOption("-a|--CaseConversionType")]
        [DefaultValue(GUIDCaseConversionType.None)]
        public GUIDCaseConversionType CaseConversionType { get; set; }

        [Description("A GUID format specifier: N (digits only), D (hyphens), B (braces), P (parentheses) or X (hex values). Defaults to D")]
        [CommandOption("-f|--fmt|--Format")]
        public string? Format { get; set; }

        [Description("The text to show for each GUID. Use {GUID} for the GUID and {INDEX} for the item number. {GUID} is added at the end if omitted")]
        [CommandOption("-d|--display|--DisplayText")]
        [DefaultValue(FORMAT_PLACEHOLDER_GUID)]
        public string? DisplayText { get; set; } = FORMAT_PLACEHOLDER_GUID;

        [Description("The delimiter written between each item. Defaults to a new line")]
        [CommandOption("-e|--Delimiter")]
        public string Delimiter { get; set; } = Environment.NewLine;

        [Description("Show a header above the output, saying how many GUIDs were generated and how")]
        [CommandOption("--ShowHeader")]
        [DefaultValue(false)]
        public bool ShowHeader { get; set; }

        [Description("Copy the output to the clipboard as well as showing it")]
        [CommandOption("-b|--copy|--CopyToClipboard")]
        [DefaultValue(false)]
        public bool CopyToClipboard { get; set; }
    }

    private readonly IClipboard _clipboard;

    public GUIDGeneratorCommand() : this(new Clipboard())
    {
    }

    internal GUIDGeneratorCommand(IClipboard clipboard)
    {
        _clipboard = clipboard;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "-c", "5" ] },
            { [ "-f", "N", "-a", "Upper" ] },
            { [ "-c", "3", "-m", "Sequential", "-d", "\"{INDEX}: {GUID}\"" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var serviceProvider = BuildServiceProvider();

        var generatorFactory = serviceProvider.GetRequiredService<IGUIDGeneratorFactory>();

        var generator = generatorFactory.Create(settings.Mode);
        generator.Reset();

        var converter = serviceProvider.GetRequiredService<IGUIDConverter>();

        // Generated once, up front: a lazy sequence would run the generator again every time it was enumerated
        var guids = settings.Text.HasAny()
            ? settings.Text.Select(t => converter.GenerateFrom(t)).ToList()
            : Enumerable.Range(1, settings.Count).Select(_ => generator.Generate()).ToList();

        var outputWriter = Console.Out;

        if (settings.ShowHeader)
            outputWriter.WriteLine(BuildHeader(guids.Count, settings));

        var clipboardValue = new StringBuilder((40 + settings.Delimiter.Length) * guids.Count);

        var index = 0;
        foreach (var guid in guids)
        {
            ++index;

            var formattedValue = BuildDisplay(guid, index, settings.DisplayText, settings.Format, settings.CaseConversionType);

            if (settings.CopyToClipboard)
            {
                if (index > 1)
                    clipboardValue.Append(settings.Delimiter);
                clipboardValue.Append(formattedValue);
            }

            if (index > 1)
                outputWriter.Write(settings.Delimiter);
            outputWriter.Write(formattedValue);
        }

        outputWriter.WriteLine();

        if (settings.CopyToClipboard)
            _clipboard.SetText(clipboardValue.ToString());

        return 0;
    }

    private static string BuildHeader(int count, Settings settings)
    {
        var plural = count == 1 ? "GUID" : "GUIDs";

        return settings.Text.HasAny()
            ? $"Generated {count} {plural} from text"
            : $"Generated {count} {plural} ({settings.Mode})";
    }

    private static IServiceProvider BuildServiceProvider()
    {
        var container = new ServiceCollection();

        container.AddTransient<IGUIDGenerator, StandardGUIDGenerator>();
        container.AddTransient<IGUIDGenerator, SequentialGUIDGenerator>();
        container.AddTransient<IGUIDGenerator, EntityFrameworkGUIDGenerator>();
        container.AddTransient<IGUIDGenerator, NHibernateGUIDCombGenerator>();

        container.AddTransient<IGUIDConverter, TextGUIDConverter>();

        container.AddTransient<IGUIDGeneratorFactory, GUIDGeneratorFactory>();

        return container.BuildServiceProvider();
    }

    private static string BuildDisplay(Guid guid, int index, string? displayText, string? format, GUIDCaseConversionType caseConversionType)
    {
        var guidValue = FormatGuid(guid, format);

        guidValue = ConvertCase(guidValue, caseConversionType);

        var textValue = ReplaceTextValues(displayText, index, guidValue);

        return textValue;
    }

    private static string ReplaceTextValues(string? displayText, int index, string guidValue)
    {
        displayText ??= string.Empty;

        if (!displayText.Contains(FORMAT_PLACEHOLDER_GUID_PREFIX))
            displayText += FORMAT_PLACEHOLDER_GUID;

        var stringFormat = displayText
                .Replace(FORMAT_PLACEHOLDER_INDEX_PREFIX, "{0")
                .Replace(FORMAT_PLACEHOLDER_GUID_PREFIX, "{1")
            ;

        var textValue = string.Format(stringFormat, index, guidValue);
        return textValue;
    }

    private static string FormatGuid(Guid guid, string? format)
    {
        return format.IsNullOrEmpty()
            ? guid.ToString()
            : guid.ToString(format);
    }

    private static string ConvertCase(string value, GUIDCaseConversionType postProcessing)
    {
        return postProcessing switch
        {
            GUIDCaseConversionType.Lower => value.ToLower(),
            GUIDCaseConversionType.Upper => value.ToUpper(),
            _ => value
        };
    }
}
