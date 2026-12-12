using Snapshooter;
using Snapshooter.Xunit3;

namespace TomlFileHandler.Tests;

/// <summary>
/// Snapshots of get and set. (delete and export are not implemented yet, so aren't covered.)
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
}
