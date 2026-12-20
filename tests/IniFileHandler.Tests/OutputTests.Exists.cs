using Snapshooter.Xunit3;

namespace IniFileHandler.Tests;

/// <summary>ValueExists, SectionExists, --IgnoreMissing, --CreateFile and the JSON export.</summary>
public sealed partial class OutputTests
{
    [Theory]
    [InlineData("Database", "Server", 0)]
    [InlineData("", "top", 0)]
    [InlineData("Database", "Nope", 1)]
    [InlineData("Nope", "Server", 1)]
    [InlineData("", "Server", 1)]
    public async Task ValueExists_exits_0_if_the_key_is_there_and_1_if_not(string section, string key, int expected)
    {
        var result = await Program.Main(["ValueExists", "-f", _iniFile, "-s", section, "-k", key]);

        result.ShouldBe(expected);
        OutputText.ToString().ShouldBeEmpty();
        ErrorText.ToString().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Database", 0)]
    [InlineData("database", 1)]   // names are case sensitive
    [InlineData("Nope", 1)]
    public async Task SectionExists_exits_0_if_the_section_is_there_and_1_if_not(string section, int expected)
    {
        var result = await Program.Main(["SectionExists", "-f", _iniFile, "-s", section]);

        result.ShouldBe(expected);
        OutputText.ToString().ShouldBeEmpty();
        ErrorText.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task SectionExists_needs_a_section_name()
    {
        var result = await Program.Main(["SectionExists", "-f", _iniFile]);

        result.ShouldNotBe(0);
    }

    [Fact]
    public async Task ValueExists_of_a_missing_file_is_an_error_not_a_no()
    {
        var result = await Program.Main(["ValueExists", "-f", Path.Combine(_root.FullName, "missing.ini"), "-k", "top"]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("does not exist");
    }

    [Fact]
    public async Task Delete_of_a_missing_key_can_be_ignored_and_the_file_keeps_every_byte()
    {
        var before = File.ReadAllBytes(_iniFile);

        var result = await Program.Main(["delete", "-f", _iniFile, "-s", "Database", "-k", "Nope", "--IgnoreMissing"]);

        result.ShouldBe(0, OutputText.ToString());
        File.ReadAllBytes(_iniFile).ShouldBe(before);
    }

    [Fact]
    public async Task Delete_of_a_key_in_a_missing_section_can_be_ignored()
    {
        (await Program.Main(["delete", "-f", _iniFile, "-s", "Nope", "-k", "Server", "-m"])).ShouldBe(0, OutputText.ToString());
        File.ReadAllText(_iniFile).ShouldBe(SampleIni);
    }

    [Fact]
    public async Task Delete_that_can_be_ignored_still_deletes_what_is_there()
    {
        var result = await Program.Main(["delete", "-f", _iniFile, "-s", "Database", "-k", "Server", "-m"]);

        result.ShouldBe(0, OutputText.ToString());
        File.ReadAllText(_iniFile).ShouldNotContain("Server");
    }

    [Fact]
    public async Task Remove_of_a_missing_section_can_be_ignored_and_the_file_keeps_every_byte()
    {
        var before = File.ReadAllBytes(_iniFile);

        var result = await Program.Main(["remove", "-f", _iniFile, "-s", "Nope", "--IgnoreMissing"]);

        result.ShouldBe(0, OutputText.ToString());
        File.ReadAllBytes(_iniFile).ShouldBe(before);
    }

    [Fact]
    public async Task Write_with_CreateFile_makes_a_new_file()
    {
        var path = Path.Combine(_root.FullName, "new.ini");

        var result = await Program.Main(["write", "-f", path, "-s", "Database", "-k", "Server", "-v", "localhost", "--CreateFile"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Write_with_CreateFile_still_updates_a_file_that_is_there()
    {
        var result = await Program.Main(["write", "-f", _iniFile, "-s", "Database", "-k", "Server", "-v", "other", "-c"]);

        result.ShouldBe(0, OutputText.ToString());
        File.ReadAllText(_iniFile).ShouldContain("Server=other");
        File.ReadAllText(_iniFile).ShouldContain("Port=1433");
    }

    [Fact]
    public async Task Write_with_CreateFile_needs_the_folder()
    {
        var path = Path.Combine(_root.FullName, "no-such-folder", "new.ini");

        var result = await Program.Main(["write", "-f", path, "-k", "a", "-v", "b", "-c"]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("folder");
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public async Task Export_as_json()
    {
        var result = await Program.Main(["export", "-f", _iniFile, "-t", "Json"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Help_for_the_ValueExists_command()
    {
        var result = await Program.Main(["ValueExists", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Help_for_the_SectionExists_command()
    {
        var result = await Program.Main(["SectionExists", "-?"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }
}
