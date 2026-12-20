using ConsoleApplications.Common.CommandLine;
using Shouldly;

namespace ConsoleApplications.Common.Tests.CommandLine;

public sealed class ArgumentsFileExpanderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "argsfiles-" + Guid.NewGuid().ToString("N"));
    private readonly string _exeDir;
    private readonly string _homeDir;
    private readonly string _currentDir;

    private static readonly CommandArgumentSchema Single = new(null, ["u"]);
    private static readonly CommandArgumentSchema[] SingleCommand = [Single];
    private static readonly CommandArgumentSchema[] MultiCommand = [new("month", ["u"]), new("year")];
    private static readonly CommandArgumentSchema[] AliasedCommand = [new("month", ["u"], ["mon", "m"]), new("year")];

    public ArgumentsFileExpanderTests()
    {
        _exeDir = Directory.CreateDirectory(Path.Combine(_root, "exe")).FullName;
        _homeDir = Directory.CreateDirectory(Path.Combine(_root, "home")).FullName;
        _currentDir = Directory.CreateDirectory(Path.Combine(_root, "cwd")).FullName;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, true);
    }

    private ArgumentsFileExpander CreateExpander() => new("App", _exeDir, _homeDir, _currentDir);

    private static void WriteFile(string directory, string name, params string[] lines)
        => File.WriteAllLines(Path.Combine(directory, name), lines);

    [Theory]
    [InlineData("month")]
    [InlineData("mon")]
    [InlineData("m")]
    public void CommandAlias_LoadsTheOptionsFileOfTheCommandItNames(string name)
    {
        WriteFile(_exeDir, "App.month.options", "-a exe");

        CreateExpander().Expand([name], AliasedCommand)
            .ShouldBe([name, "-a", "exe"]);
    }

    [Fact]
    public void CommandAlias_UsesTheFlagsOfTheCommandItNames()
    {
        CreateExpander().Expand(["mon", "-u-"], AliasedCommand)
            .ShouldBe(["mon", "-u=false"]);
    }

    [Fact]
    public void UnknownCommandName_IsNotTreatedAsAnAlias()
    {
        WriteFile(_exeDir, "App.month.options", "-a exe");

        CreateExpander().Expand(["mnth"], AliasedCommand).ShouldBe(["mnth"]);
    }

    [Fact]
    public void NoFiles_ReturnsArgumentsUnchanged()
    {
        CreateExpander().Expand(["-a", "1"], SingleCommand).ShouldBe(["-a", "1"]);
    }

    [Fact]
    public void FileOptions_AreAddedBeforeCommandLine()
    {
        WriteFile(_exeDir, "App.options", "-t 600", "-hlc \"=\"");

        CreateExpander().Expand(["-x", "1"], SingleCommand)
            .ShouldBe(["-t", "600", "-hlc", "=", "-x", "1"]);
    }

    [Fact]
    public void FilesLoadInOrder_ExeThenHomeThenCurrent()
    {
        WriteFile(_exeDir, "App.options", "-a exe");
        WriteFile(_homeDir, "App.options", "-a home");
        WriteFile(_currentDir, "App.options", "-a cwd");

        CreateExpander().Expand([], SingleCommand)
            .ShouldBe(["-a", "exe", "-a", "home", "-a", "cwd"]);
    }

    [Fact]
    public void IgnoreDefault_SkipsExeAndHomeFiles()
    {
        WriteFile(_exeDir, "App.options", "-a exe");
        WriteFile(_homeDir, "App.options", "-a home");
        WriteFile(_currentDir, "App.options", "-a cwd");

        CreateExpander().Expand(["-@"], SingleCommand)
            .ShouldBe(["-a", "cwd", "--ignore-default-arguments-file"]);
    }

    [Fact]
    public void IgnoreLocal_SkipsCurrentFolderFile()
    {
        WriteFile(_exeDir, "App.options", "-a exe");
        WriteFile(_currentDir, "App.options", "-a cwd");

        CreateExpander().Expand(["--ignore-local-arguments-file"], SingleCommand)
            .ShouldBe(["-a", "exe", "--ignore-local-arguments-file"]);
    }

    [Fact]
    public void ShortIgnoreOptions_AreTranslatedToLongNames()
    {
        CreateExpander().Expand(["-@", "-$"], SingleCommand)
            .ShouldBe(["--ignore-default-arguments-file", "--ignore-local-arguments-file"]);
    }

    [Fact]
    public void ShortVersionOption_IsTranslatedToLongName_WithoutReadingOptionsFiles()
    {
        WriteFile(_exeDir, "App.options", "-a exe");

        CreateExpander().Expand(["-!"], SingleCommand)
            .ShouldBe(["--version"]);
    }

    [Theory]
    [InlineData("-!")]
    [InlineData("--version")]
    public void Version_AnywhereOnTheCommandLine_ReplacesTheWholeCommandLine(string versionOption)
    {
        // Spectre only honours --version as the first argument, so anything else on the command line is dropped
        WriteFile(_exeDir, "App.options", "-a exe");

        CreateExpander().Expand(["text", "-a", "1", versionOption], SingleCommand).ShouldBe(["--version"]);
        CreateExpander().Expand(["month", "-u", versionOption, "-y", "2000"], MultiCommand).ShouldBe(["--version"]);
        CreateExpander().Expand([versionOption, "text"], SingleCommand).ShouldBe(["--version"]);
    }

    [Theory]
    [InlineData("-u-", "-u=false")]
    [InlineData("-u+", "-u=true")]
    public void FlagSuffix_IsTranslatedToAnExplicitValue(string token, string expected)
    {
        CreateExpander().Expand([token], SingleCommand).ShouldBe([expected]);
    }

    [Theory]
    [InlineData("--show-header-", "--show-header=false")]
    [InlineData("--show-header+", "--show-header=true")]
    public void LongFlagSuffix_IsTranslatedToAnExplicitValue(string token, string expected)
    {
        CreateExpander().Expand([token], [new CommandArgumentSchema(null, ["show-header"])]).ShouldBe([expected]);
    }

    [Fact]
    public void Suffix_OnAnOptionThatIsNotAFlag_IsLeftAlone()
    {
        CreateExpander().Expand(["-a-", "--other+"], SingleCommand).ShouldBe(["-a-", "--other+"]);
    }

    [Fact]
    public void Suffix_OnlyAppliesToTheFlagsOfTheCommandBeingRun()
    {
        CreateExpander().Expand(["year", "-u-"], MultiCommand).ShouldBe(["year", "-u-"]);
        CreateExpander().Expand(["month", "-u-"], MultiCommand).ShouldBe(["month", "-u=false"]);
    }

    [Fact]
    public void CommandLineFlagSuffix_OverridesAnArgumentsFile()
    {
        WriteFile(_exeDir, "App.options", "-u");

        CreateExpander().Expand(["-u-"], SingleCommand)
            .ShouldBe(["-u", "-u=false"]);
    }

    [Fact]
    public void FlagSuffix_InAnArgumentsFile_IsTranslated()
    {
        WriteFile(_exeDir, "App.options", "-u-");

        CreateExpander().Expand([], SingleCommand)
            .ShouldBe(["-u=false"]);
    }

    [Fact]
    public void FlagSuffix_DoesNotConsumeTheFollowingValue_WhenCountingPositionals()
    {
        WriteFile(_exeDir, "App.options", "file-one", "file-two");

        // "-u-" is a flag, so "cmd-line-one" is a positional and overrides the first one from the file
        CreateExpander().Expand(["-u-", "cmd-line-one"], SingleCommand)
            .ShouldBe(["-u=false", "cmd-line-one", "file-two"]);
    }

    [Fact]
    public void SameFolderForExeAndCurrent_LoadsFileOnce()
    {
        WriteFile(_exeDir, "App.options", "-a exe");
        var expander = new ArgumentsFileExpander("App", _exeDir, _homeDir, _exeDir);

        expander.Expand([], SingleCommand).ShouldBe(["-a", "exe"]);
    }

    [Fact]
    public void FilePositional_FillsMissingCommandLinePositional()
    {
        WriteFile(_exeDir, "App.options", "\"Pls wait\"", "-t 600");

        CreateExpander().Expand([], SingleCommand)
            .ShouldBe(["-t", "600", "Pls wait"]);
    }

    [Fact]
    public void CommandLinePositional_OverridesFilePositional()
    {
        WriteFile(_exeDir, "App.options", "\"Pls wait\"", "-t 600");

        CreateExpander().Expand(["Hurry"], SingleCommand)
            .ShouldBe(["-t", "600", "Hurry"]);
    }

    [Fact]
    public void OptionValue_IsNotCountedAsPositional()
    {
        WriteFile(_exeDir, "App.options", "filepos");

        // -x takes a value, so "1" isn't a positional and the file one still applies
        CreateExpander().Expand(["-x", "1"], SingleCommand)
            .ShouldBe(["-x", "1", "filepos"]);
    }

    [Fact]
    public void FlagOption_DoesNotConsumeFollowingPositional()
    {
        WriteFile(_exeDir, "App.options", "filepos");

        // -u is a flag, so "cmdpos" is a positional and overrides the file one
        CreateExpander().Expand(["-u", "cmdpos"], SingleCommand)
            .ShouldBe(["-u", "cmdpos"]);
    }

    [Fact]
    public void MultiCommand_UsesCommandSpecificFileName_AndInsertsAfterCommand()
    {
        WriteFile(_exeDir, "App.month.options", "-y 2020");
        WriteFile(_exeDir, "App.year.options", "-y 1999");
        WriteFile(_exeDir, "App.options", "-y 1");

        CreateExpander().Expand(["month", "-m", "2"], MultiCommand)
            .ShouldBe(["month", "-y", "2020", "-m", "2"]);
    }

    [Fact]
    public void MultiCommand_UnknownCommand_IsLeftAlone()
    {
        WriteFile(_exeDir, "App.month.options", "-y 2020");

        CreateExpander().Expand(["bogus"], MultiCommand).ShouldBe(["bogus"]);
    }

    [Fact]
    public void IncludeFile_IsExpandedInPlace()
    {
        WriteFile(_currentDir, "extra.txt", "-y 1999", "\"two words\"");

        CreateExpander().Expand(["-m", "2", "@extra.txt"], SingleCommand)
            .ShouldBe(["-m", "2", "-y", "1999", "two words"]);
    }

    [Fact]
    public void DoubleAt_IsEscapeForLiteralAt()
    {
        CreateExpander().Expand(["@@someone", "@@"], SingleCommand)
            .ShouldBe(["@someone", "@"]);
    }

    [Fact]
    public void IncludeFile_ContainingNestedInclude_Throws()
    {
        WriteFile(_currentDir, "outer.txt", "-y 1999", "@inner.txt");
        WriteFile(_currentDir, "inner.txt", "-m 2");

        var ex = Should.Throw<InvalidDataException>(() => CreateExpander().Expand(["@outer.txt"], SingleCommand));
        ex.Message.ShouldContain("line 2");
    }

    [Fact]
    public void OptionsFile_ContainingInclude_Throws()
    {
        WriteFile(_exeDir, "App.options", "@other.txt");

        Should.Throw<InvalidDataException>(() => CreateExpander().Expand([], SingleCommand));
    }

    [Fact]
    public void DoubleAtLine_InFile_IsLiteralAt()
    {
        WriteFile(_exeDir, "App.options", "@@someone");

        CreateExpander().Expand([], SingleCommand).ShouldBe(["@someone"]);
    }

    [Fact]
    public void IncludeFile_Missing_Throws()
    {
        Should.Throw<FileNotFoundException>(() => CreateExpander().Expand(["@nope.txt"], SingleCommand));
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("-?")]
    [InlineData("--help")]
    [InlineData("--version")]
    public void HelpAndVersion_SkipExpansion(string option)
    {
        WriteFile(_exeDir, "App.options", "-a exe");

        CreateExpander().Expand([option], SingleCommand).ShouldBe([option]);
    }

    [Fact]
    public void BlankLines_AreIgnored()
    {
        WriteFile(_exeDir, "App.options", "", "  -a 1  ", "   ");

        CreateExpander().Expand([], SingleCommand).ShouldBe(["-a", "1"]);
    }

    [Theory]
    [InlineData("App", null, "App.options")]
    [InlineData("App", "", "App.options")]
    [InlineData("App", "get", "App.get.options")]
    public void GetFileName_Variants(string app, string? command, string expected)
    {
        ArgumentsFileExpander.GetFileName(app, command).ShouldBe(expected);
    }
}
