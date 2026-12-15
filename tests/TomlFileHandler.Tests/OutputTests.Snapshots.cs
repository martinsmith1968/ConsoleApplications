using Snapshooter;
using Snapshooter.Xunit3;

namespace TomlFileHandler.Tests;

/// <summary>
/// Snapshots of get, set, delete and export.
/// </summary>
public partial class OutputTests : IDisposable
{
    private const string SampleToml = "title = \"Example\"\n\n[database]\nserver = \"192.168.1.1\"\nport = 8080\nenabled = true\nratio = 1.5\n";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("TomlFileHandlerOutputTests");

    public void Dispose() => _root.Delete(true);

    private string CreateTomlFile()
    {
        var path = Path.Combine(_root.FullName, "sample.toml");
        File.WriteAllText(path, SampleToml);
        return path;
    }

    [Fact]
    public async Task Get_a_string_value()
    {
        var result = await Program.Main(["get", "-f", CreateTomlFile(), "-s", "database", "-n", "server"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Get_a_top_level_value()
    {
        var result = await Program.Main(["get", "-f", CreateTomlFile(), "-n", "title"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("port", "Int")]
    [InlineData("enabled", "Bool")]
    [InlineData("ratio", "Float")]
    public async Task Get_a_typed_value(string key, string type)
    {
        var result = await Program.Main(["get", "-f", CreateTomlFile(), "-s", "database", "-n", key, "-t", type]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(type));
    }

    [Fact]
    public async Task Get_a_missing_key_fails()
    {
        var result = await Program.Main(["get", "-f", CreateTomlFile(), "-s", "database", "-n", "nope"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Get_from_a_missing_section_fails()
    {
        var result = await Program.Main(["get", "-f", CreateTomlFile(), "-s", "nosuchsection", "-n", "server"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Get_from_a_missing_file_fails()
    {
        var result = await Program.Main(["get", "-f", Path.Combine(_root.FullName, "missing.toml"), "-n", "title"]);

        result.ShouldBe(1);
    }

    [Fact]
    public async Task Set_changes_a_value()
    {
        var path = CreateTomlFile();

        var result = await Program.Main(["set", "-f", path, "-s", "database", "-n", "server", "-v", "localhost"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Set_can_be_read_back_with_get()
    {
        var path = CreateTomlFile();

        (await Program.Main(["set", "-f", path, "-s", "cache", "-n", "size", "-v", "10"])).ShouldBe(0, OutputText.ToString());
        OutputText.Clear();

        var result = await Program.Main(["get", "-f", path, "-s", "cache", "-n", "size"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().Trim().ShouldBe("10");
    }

    // ---------------------------------------------------------------------------------------------- delete

    [Fact]
    public async Task Delete_a_key()
    {
        var path = CreateTomlFile();

        var result = await Program.Main(["delete", "-f", path, "-s", "database", "-n", "port"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Delete_a_top_level_key()
    {
        var path = CreateTomlFile();

        var result = await Program.Main(["delete", "-f", path, "-n", "title"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Delete_a_whole_section()
    {
        var path = CreateTomlFile();

        var result = await Program.Main(["delete", "-f", path, "-s", "database"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(File.ReadAllText(path));
    }

    [Fact]
    public async Task Delete_can_be_checked_with_get()
    {
        var path = CreateTomlFile();

        (await Program.Main(["delete", "-f", path, "-s", "database", "-n", "server"])).ShouldBe(0, OutputText.ToString());
        OutputText.Clear();

        (await Program.Main(["get", "-f", path, "-s", "database", "-n", "server"])).ShouldBe(1);
        OutputText.Clear();
        (await Program.Main(["get", "-f", path, "-s", "database", "-n", "port"])).ShouldBe(0);
        OutputText.ToString().Trim().ShouldBe("8080");
    }

    [Theory]
    [InlineData("database", "nope")]
    [InlineData("nosuchsection", "server")]
    [InlineData("", "nope")]
    public async Task Delete_of_a_missing_key_fails_and_leaves_the_file_alone(string section, string key)
    {
        var path = CreateTomlFile();
        var before = File.ReadAllBytes(path);

        var result = await Program.Main(["delete", "-f", path, "-s", section, "-n", key]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("not found");
        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public async Task Delete_of_a_missing_section_fails_and_leaves_the_file_alone()
    {
        var path = CreateTomlFile();
        var before = File.ReadAllBytes(path);

        var result = await Program.Main(["delete", "-f", path, "-s", "nosuchsection"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("Section: nosuchsection not found");
        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public async Task Delete_needs_a_key_or_a_section()
    {
        var path = CreateTomlFile();

        var result = await Program.Main(["delete", "-f", path]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("KeyName");
        File.ReadAllText(path).ShouldBe(SampleToml);
    }

    // ---------------------------------------------------------------------------------------------- export

    [Fact]
    public async Task Export_as_json_is_the_default()
    {
        var result = await Program.Main(["export", "-f", CreateTomlFile()]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Export_as_ini()
    {
        var result = await Program.Main(["export", "-f", CreateTomlFile(), "-t", "INI"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Export_to_a_file()
    {
        var output = Path.Combine(_root.FullName, "out.json");

        var result = await Program.Main(["export", "-f", CreateTomlFile(), "-o", output]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldBeEmpty();
        File.ReadAllText(output).ShouldContain("\"server\": \"192.168.1.1\"");
    }

    [Fact]
    public async Task Export_wont_replace_a_file_without_overwrite()
    {
        var output = Path.Combine(_root.FullName, "out.json");
        File.WriteAllText(output, "keep me");

        var result = await Program.Main(["export", "-f", CreateTomlFile(), "-o", output]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("--overwrite");
        File.ReadAllText(output).ShouldBe("keep me");

        OutputText.Clear();
        (await Program.Main(["export", "-f", CreateTomlFile(), "-o", output, "--overwrite"])).ShouldBe(0, OutputText.ToString());
        File.ReadAllText(output).ShouldContain("database");
    }

    [Fact]
    public async Task Export_from_a_missing_file_fails()
    {
        var result = await Program.Main(["export", "-f", Path.Combine(_root.FullName, "missing.toml")]);

        result.ShouldNotBe(0);
    }
}
