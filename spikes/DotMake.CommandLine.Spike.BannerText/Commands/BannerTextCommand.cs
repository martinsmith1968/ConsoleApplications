using BannerText.Configuration;
using BannerText.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BannerText.Commands;

/// <summary>
/// The DotMake.CommandLine equivalent of <c>apps/BannerText/Commands/BannerTextCommand.cs</c>: one class holds
/// the options, their defaults and what the command does, instead of a Command + nested Settings pair.
/// </summary>
/// <remarks>
/// NameCasingConvention keeps the app's existing PascalCase long names (--HeaderLineChar); DotMake would
/// otherwise generate kebab-case ones (--header-line-char). ShortFormAutoGenerate is off because the app's
/// short forms are hand-picked (--hlc, --tpgs) rather than initials.
/// </remarks>
[CliCommand(
    Description = "Prints text banners, with alignment and header/footer/affix options",
    NameCasingConvention = CliNameCasingConvention.PascalCase,
    ShortFormAutoGenerate = CliNameAutoGenerate.None)]
[CliExamples(
    "\"Hello World\"",
    "\"Hello World\" --minl 80",
    "\"Hello World\" --minl 80 --ta Center",
    "\"Hello World\" --hlc # --flc # --tlc #")]
public class BannerTextCommand
{
    private const int HeaderFooterLineCountLimit = 100;
    private const int AffixSizeLimit = 1000;
    private const int TotalLengthLimit = 10000;

    [CliArgument(Name = "text", Description = "The text line(s) to display", Required = true, Arity = CliArgumentArity.OneOrMore)]
    public string[] Text { get; set; } = [];

    [CliOption(Aliases = ["--hlc"], Description = "The character to use for header lines")]
    public char HeaderLineChar { get; set; } = '*';

    [CliOption(Aliases = ["--hln"], Description = "The number of header lines to print")]
    public int HeaderLineCount { get; set; } = 1;

    [CliOption(Aliases = ["--flc"], Description = "The character to use for footer lines")]
    public char FooterLineChar { get; set; } = '*';

    [CliOption(Aliases = ["--fln"], Description = "The number of footer lines to print")]
    public int FooterLineCount { get; set; } = 1;

    [CliOption(Aliases = ["--tlc"], Description = "The character to use for the text line prefix/suffix")]
    public char TextLineChar { get; set; } = '*';

    [CliOption(Aliases = ["--tpc"], Description = "The number of prefix characters before each text line")]
    public int TitlePrefixCount { get; set; } = 2;

    [CliOption(Aliases = ["--tsc"], Description = "The number of suffix characters after each text line")]
    public int TitleSuffixCount { get; set; } = 2;

    [CliOption(Aliases = ["--tpgs"], Description = "The gap size between the prefix and the text")]
    public int TitlePrefixGapSize { get; set; } = 2;

    [CliOption(Aliases = ["--tsgs"], Description = "The gap size between the text and the suffix")]
    public int TitleSuffixGapSize { get; set; } = 2;

    [CliOption(Aliases = ["--ta"], Description = "How to align the text line(s)")]
    public TextAlignmentType Alignment { get; set; } = TextAlignmentType.Left;

    [CliOption(Aliases = ["--minl"], Description = "The minimum total line length")]
    public int MinTotalLength { get; set; }

    [CliOption(Aliases = ["--maxl"], Description = "The maximum total line length")]
    public int MaxTotalLength { get; set; }

    /// <summary>
    /// The app's <c>Settings.Validate()</c>. DotMake has no equivalent hook - its declarative validation covers
    /// file/directory/URI rules and a regex pattern, but not numeric ranges or one field against another - so
    /// this is called from <see cref="Run"/> and its message is written out by hand.
    /// </summary>
    private string Validate()
    {
        if (HeaderLineCount is < 0 or > HeaderFooterLineCountLimit)
            return $"{nameof(HeaderLineCount)} must be between 0 and {HeaderFooterLineCountLimit}";
        if (FooterLineCount is < 0 or > HeaderFooterLineCountLimit)
            return $"{nameof(FooterLineCount)} must be between 0 and {HeaderFooterLineCountLimit}";

        if (TitlePrefixCount is < 0 or > AffixSizeLimit)
            return $"{nameof(TitlePrefixCount)} must be between 0 and {AffixSizeLimit}";
        if (TitleSuffixCount is < 0 or > AffixSizeLimit)
            return $"{nameof(TitleSuffixCount)} must be between 0 and {AffixSizeLimit}";
        if (TitlePrefixGapSize is < 0 or > AffixSizeLimit)
            return $"{nameof(TitlePrefixGapSize)} must be between 0 and {AffixSizeLimit}";
        if (TitleSuffixGapSize is < 0 or > AffixSizeLimit)
            return $"{nameof(TitleSuffixGapSize)} must be between 0 and {AffixSizeLimit}";

        if (MinTotalLength is < 0 or > TotalLengthLimit)
            return $"{nameof(MinTotalLength)} must be between 0 and {TotalLengthLimit}";
        if (MaxTotalLength is < 0 or > TotalLengthLimit)
            return $"{nameof(MaxTotalLength)} must be between 0 and {TotalLengthLimit}";

        if (MaxTotalLength > 0 && MinTotalLength > MaxTotalLength)
            return $"{nameof(MinTotalLength)} ({MinTotalLength}) must not be greater than {nameof(MaxTotalLength)} ({MaxTotalLength})";

        return null;
    }

    public BannerOptions ToBannerOptions() => new()
    {
        HeaderLineChar = HeaderLineChar,
        HeaderLineCount = HeaderLineCount,
        FooterLineChar = FooterLineChar,
        FooterLineCount = FooterLineCount,
        TextLineChar = TextLineChar,
        TitlePrefixCount = TitlePrefixCount,
        TitleSuffixCount = TitleSuffixCount,
        TitlePrefixGapSize = TitlePrefixGapSize,
        TitleSuffixGapSize = TitleSuffixGapSize,
        Alignment = Alignment,
        MinTotalLength = MinTotalLength,
        MaxTotalLength = MaxTotalLength,
    };

    public int Run()
    {
        var error = Validate();
        if (error is not null)
        {
            Console.Error.WriteLine($"ERROR: {error}");
            return 1;
        }

        var lines = BannerRenderer.Generate(Text, ToBannerOptions());

        foreach (var line in lines)
        {
            Console.Out.WriteLine(line);
        }

        return 0;
    }
}
