// The project is <Nullable>disable</Nullable>, so the string? on the index theory parameter below
// needs an annotations context of its own (CS8632). Enabling it project-wide brings 20+ CS8603 /
// CS8604 warnings in with it, which is a change of its own rather than a fix for this one.
#nullable enable

using Snapshooter.Xunit3;

namespace TomlFileHandler.Tests;

/// <summary>ValueExists, SectionExists, --IgnoreMissing and --CreateFile.</summary>
public partial class OutputTests
{
    private const string ArrayToml = "ports = [80, 443]\ntitle = \"x\"\n\n[database]\nserver = \"a\"\n";

    private string CreateArrayTomlFile()
    {
        var path = Path.Combine(_root.FullName, "array.toml");
        File.WriteAllText(path, ArrayToml);
        return path;
    }

    [Theory]
    [InlineData("database", "server", null, 0)]
    [InlineData("", "title", null, 0)]
    [InlineData("database", "nope", null, 1)]
    [InlineData("nope", "server", null, 1)]
    [InlineData("", "server", null, 1)]
    [InlineData("", "ports", "1", 0)]
    [InlineData("", "ports", "-1", 0)]    // counts back from the end
    [InlineData("", "ports", "2", 1)]
    [InlineData("", "ports", "-3", 1)]
    [InlineData("", "title", "0", 1)]     // not an array, so it has no elements
    public async Task ValueExists_exits_0_if_it_is_there_and_1_if_not(string section, string key, string? index, int expected)
    {
        var args = new List<string> { "ValueExists", "-f", CreateArrayTomlFile(), "-s", section, "-n", key };
        if (index is not null)
            args.AddRange(["-i", index]);

        var result = await Program.Main([.. args]);

        result.ShouldBe(expected);
        OutputText.ToString().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("database", 0)]
    [InlineData("nope", 1)]
    [InlineData("title", 1)]   // a plain value is not a section
    public async Task SectionExists_exits_0_if_the_section_is_there_and_1_if_not(string section, int expected)
    {
        var result = await Program.Main(["SectionExists", "-f", CreateArrayTomlFile(), "-s", section]);

        result.ShouldBe(expected);
        OutputText.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task ValueExists_of_a_missing_file_is_an_error_not_a_no()
    {
        var result = await Program.Main(["ValueExists", "-f", Path.Combine(_root.FullName, "missing.toml"), "-n", "x"]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("does not exist");
    }

    [Theory]
    [InlineData("database", "nope")]
    [InlineData("nosuchsection", "server")]
    public async Task Delete_of_a_missing_key_can_be_ignored_and_the_file_keeps_every_byte(string section, string key)
    {
        var path = CreateTomlFile();
        var before = File.ReadAllBytes(path);

        var result = await Program.Main(["delete", "-f", path, "-s", section, "-n", key, "--IgnoreMissing"]);

        result.ShouldBe(0, OutputText.ToString());
        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public async Task Delete_of_a_missing_section_can_be_ignored()
    {
        var path = CreateTomlFile();
        var before = File.ReadAllBytes(path);

        (await Program.Main(["delete", "-f", path, "-s", "nosuchsection", "-m"])).ShouldBe(0, OutputText.ToString());
        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public async Task Delete_that_can_be_ignored_still_deletes_what_is_there()
    {
        var path = CreateTomlFile();

        (await Program.Main(["delete", "-f", path, "-s", "database", "-n", "server", "-m"])).ShouldBe(0, OutputText.ToString());
        File.ReadAllText(path).ShouldNotContain("server");
    }

    [Fact]
    public async Task Set_with_CreateFile_makes_a_new_file()
    {
        var path = Path.Combine(_root.FullName, "new.toml");

        var result = await Program.Main(["set", "-f", path, "-s", "database", "-n", "server", "-v", "localhost", "--CreateFile"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Set_with_CreateFile_still_updates_a_file_that_is_there()
    {
        var path = CreateTomlFile();

        (await Program.Main(["set", "-f", path, "-s", "database", "-n", "server", "-v", "other", "-c"])).ShouldBe(0, OutputText.ToString());

        var text = File.ReadAllText(path);
        text.ShouldContain("other");
        text.ShouldContain("8080");
    }

    [Fact]
    public async Task Set_without_CreateFile_does_not_make_a_file()
    {
        var path = Path.Combine(_root.FullName, "new.toml");

        (await Program.Main(["set", "-f", path, "-n", "a", "-v", "b"])).ShouldNotBe(0);
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public async Task Set_with_CreateFile_needs_the_folder()
    {
        var path = Path.Combine(_root.FullName, "no-such-folder", "new.toml");

        (await Program.Main(["set", "-f", path, "-n", "a", "-v", "b", "-c"])).ShouldNotBe(0);
        OutputText.ToString().ShouldContain("folder");
    }

    [Theory]
    [InlineData("5", "Key: ports[5] not found")]
    [InlineData("-9", "Key: ports[-9] not found")]
    public async Task Get_of_an_element_that_is_not_there_says_which(string index, string message)
    {
        var result = await Program.Main(["get", "-f", CreateArrayTomlFile(), "-n", "ports", "-i", index]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain(message);
    }

    [Fact]
    public async Task Get_of_an_element_of_something_that_is_not_an_array_says_so()
    {
        var result = await Program.Main(["get", "-f", CreateArrayTomlFile(), "-n", "title", "-i", "0"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("'title' is not an array");
        OutputText.ToString().ShouldNotContain("Actual value");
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
