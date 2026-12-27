using System.CommandLine;
using System.CommandLine.Parsing;
using BannerText.Configuration;
using BannerText.Services;
using SystemCommandLine.Spike.Common;

namespace BannerText.Commands;

/// <summary>
/// The System.CommandLine equivalent of <c>apps/BannerText/Commands/BannerTextCommand.cs</c>: the command,
/// its options and what it does, as one object.
/// </summary>
/// <remarks>
/// <para>
/// There are no attributes and no model binding, so each option is a field holding an
/// <see cref="Option{T}"/>, and the action reads the values back out of the
/// <see cref="System.CommandLine.ParseResult"/> by those same objects. Spectre and DotMake both bind to
/// properties on a settings class instead, which is why this file is longer than either of theirs despite
/// doing the same work: thirteen options are declared once as fields and read a second time in
/// <see cref="ToBannerOptions"/>.
/// </para>
/// <para>
/// The option names keep the app's existing PascalCase (<c>--HeaderLineChar</c>) and hand-picked short forms
/// (<c>--hlc</c>). Nothing is generated from the property name, so there is no casing convention to set and
/// no automatic short form to turn off - the names are only ever what is written here.
/// </para>
/// </remarks>
public sealed class BannerTextCommand : AppRootCommand
{
    private const int HeaderFooterLineCountLimit = 100;
    private const int AffixSizeLimit = 1000;
    private const int TotalLengthLimit = 10000;

    // The first string is the name, the rest are aliases. The help lists the name first, then the aliases,
    // so the short forms are given as the name to keep the app's "--hlc, --HeaderLineChar" order.
    private readonly Argument<string[]> _text = new("text")
    {
        Description = "The text line(s) to display",
        Arity = ArgumentArity.OneOrMore,
    };

    private readonly Option<char> _headerLineChar = new("--hlc", "--HeaderLineChar")
    {
        Description = "The character to use for header lines",
        DefaultValueFactory = _ => '*',
    };

    private readonly Option<int> _headerLineCount = new("--hln", "--HeaderLineCount")
    {
        Description = "The number of header lines to print",
        DefaultValueFactory = _ => 1,
    };

    private readonly Option<char> _footerLineChar = new("--flc", "--FooterLineChar")
    {
        Description = "The character to use for footer lines",
        DefaultValueFactory = _ => '*',
    };

    private readonly Option<int> _footerLineCount = new("--fln", "--FooterLineCount")
    {
        Description = "The number of footer lines to print",
        DefaultValueFactory = _ => 1,
    };

    private readonly Option<char> _textLineChar = new("--tlc", "--TextLineChar")
    {
        Description = "The character to use for the text line prefix/suffix",
        DefaultValueFactory = _ => '*',
    };

    private readonly Option<int> _titlePrefixCount = new("--tpc", "--TitlePrefixCount")
    {
        Description = "The number of prefix characters before each text line",
        DefaultValueFactory = _ => 2,
    };

    private readonly Option<int> _titleSuffixCount = new("--tsc", "--TitleSuffixCount")
    {
        Description = "The number of suffix characters after each text line",
        DefaultValueFactory = _ => 2,
    };

    private readonly Option<int> _titlePrefixGapSize = new("--tpgs", "--TitlePrefixGapSize")
    {
        Description = "The gap size between the prefix and the text",
        DefaultValueFactory = _ => 2,
    };

    private readonly Option<int> _titleSuffixGapSize = new("--tsgs", "--TitleSuffixGapSize")
    {
        Description = "The gap size between the text and the suffix",
        DefaultValueFactory = _ => 2,
    };

    private readonly Option<TextAlignmentType> _alignment = new("--ta", "--Alignment")
    {
        Description = "How to align the text line(s)",
        DefaultValueFactory = _ => TextAlignmentType.Left,
    };

    private readonly Option<int> _minTotalLength = new("--minl", "--MinTotalLength")
    {
        Description = "The minimum total line length",
        DefaultValueFactory = _ => 0,
    };

    private readonly Option<int> _maxTotalLength = new("--maxl", "--MaxTotalLength")
    {
        Description = "The maximum total line length",
        DefaultValueFactory = _ => 0,
    };

    public BannerTextCommand()
        : base("Prints text banners, with alignment and header/footer/affix options")
    {
        Add(_text);

        Add(_headerLineChar);
        Add(_headerLineCount);
        Add(_footerLineChar);
        Add(_footerLineCount);
        Add(_textLineChar);
        Add(_titlePrefixCount);
        Add(_titleSuffixCount);
        Add(_titlePrefixGapSize);
        Add(_titleSuffixGapSize);
        Add(_alignment);
        Add(_minTotalLength);
        Add(_maxTotalLength);

        Examples =
        [
            "\"Hello World\"",
            "\"Hello World\" --minl 80",
            "\"Hello World\" --minl 80 --ta Center",
            "\"Hello World\" --hlc # --flc # --tlc #",
        ];

        Validators.Add(Validate);

        SetAction(Run);
    }

    /// <summary>
    /// The app's <c>Settings.Validate()</c>, ported as it stands.
    /// </summary>
    /// <remarks>
    /// <see cref="Command.Validators"/> is a real hook: it runs as part of parsing, and
    /// <see cref="SymbolResult.AddError"/> adds a parse error, so the action never runs and the app's own exit
    /// code and error formatting are used. Spectre has the same thing in <c>Settings.Validate()</c>; DotMake
    /// has nothing like it, and the DotMake spike had to call its validation by hand from <c>Run()</c>.
    /// </remarks>
    private void Validate(CommandResult result)
    {
        var headerLineCount = result.GetValue(_headerLineCount);
        var footerLineCount = result.GetValue(_footerLineCount);
        var titlePrefixCount = result.GetValue(_titlePrefixCount);
        var titleSuffixCount = result.GetValue(_titleSuffixCount);
        var titlePrefixGapSize = result.GetValue(_titlePrefixGapSize);
        var titleSuffixGapSize = result.GetValue(_titleSuffixGapSize);
        var minTotalLength = result.GetValue(_minTotalLength);
        var maxTotalLength = result.GetValue(_maxTotalLength);

        if (headerLineCount is < 0 or > HeaderFooterLineCountLimit)
            result.AddError($"HeaderLineCount must be between 0 and {HeaderFooterLineCountLimit}");
        if (footerLineCount is < 0 or > HeaderFooterLineCountLimit)
            result.AddError($"FooterLineCount must be between 0 and {HeaderFooterLineCountLimit}");

        if (titlePrefixCount is < 0 or > AffixSizeLimit)
            result.AddError($"TitlePrefixCount must be between 0 and {AffixSizeLimit}");
        if (titleSuffixCount is < 0 or > AffixSizeLimit)
            result.AddError($"TitleSuffixCount must be between 0 and {AffixSizeLimit}");
        if (titlePrefixGapSize is < 0 or > AffixSizeLimit)
            result.AddError($"TitlePrefixGapSize must be between 0 and {AffixSizeLimit}");
        if (titleSuffixGapSize is < 0 or > AffixSizeLimit)
            result.AddError($"TitleSuffixGapSize must be between 0 and {AffixSizeLimit}");

        if (minTotalLength is < 0 or > TotalLengthLimit)
            result.AddError($"MinTotalLength must be between 0 and {TotalLengthLimit}");
        if (maxTotalLength is < 0 or > TotalLengthLimit)
            result.AddError($"MaxTotalLength must be between 0 and {TotalLengthLimit}");

        if (maxTotalLength > 0 && minTotalLength > maxTotalLength)
            result.AddError($"MinTotalLength ({minTotalLength}) must not be greater than MaxTotalLength ({maxTotalLength})");
    }

    private BannerOptions ToBannerOptions(ParseResult parseResult) => new()
    {
        HeaderLineChar = parseResult.GetValue(_headerLineChar),
        HeaderLineCount = parseResult.GetValue(_headerLineCount),
        FooterLineChar = parseResult.GetValue(_footerLineChar),
        FooterLineCount = parseResult.GetValue(_footerLineCount),
        TextLineChar = parseResult.GetValue(_textLineChar),
        TitlePrefixCount = parseResult.GetValue(_titlePrefixCount),
        TitleSuffixCount = parseResult.GetValue(_titleSuffixCount),
        TitlePrefixGapSize = parseResult.GetValue(_titlePrefixGapSize),
        TitleSuffixGapSize = parseResult.GetValue(_titleSuffixGapSize),
        Alignment = parseResult.GetValue(_alignment),
        MinTotalLength = parseResult.GetValue(_minTotalLength),
        MaxTotalLength = parseResult.GetValue(_maxTotalLength),
    };

    private int Run(ParseResult parseResult)
    {
        var lines = BannerRenderer.Generate(parseResult.GetRequiredValue(_text), ToBannerOptions(parseResult));

        foreach (var line in lines)
        {
            parseResult.InvocationConfiguration.Output.WriteLine(line);
        }

        return 0;
    }
}
