using ConsoleApplications.Tests.Common;
using Snapshooter.Xunit3;

namespace IniFileHandler.Tests;

public sealed partial class OutputTests : BaseOutputTest, IDisposable
{
    private const string SampleIni = "; sample\r\ntop=global value\r\n\r\n[Database]\r\nServer=localhost\r\nPort=1433\r\n";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("IniFileHandlerOutputTests");
    private readonly string _iniFile;

    public OutputTests() : base(typeof(Program))
    {
        _iniFile = Path.Combine(_root.FullName, "settings.ini");
        File.WriteAllText(_iniFile, SampleIni);
    }

    public void Dispose() => _root.Delete(true);

    [Fact]
    public async Task Read_prints_the_value_of_a_key_in_a_section()
    {
        var result = await Program.Main(["read", "-f", _iniFile, "-s", "Database", "-k", "Server"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Read_prints_the_value_of_a_key_in_the_global_section()
    {
        var result = await Program.Main(["read", "-f", _iniFile, "-k", "top"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Read_of_a_missing_key_fails()
    {
        var result = await Program.Main(["read", "-f", _iniFile, "-s", "Database", "-k", "Nope"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldNotContain("localhost");
    }

    [Fact]
    public async Task Read_of_a_missing_file_fails()
    {
        var result = await Program.Main(["read", "-f", Path.Combine(_root.FullName, "missing.ini"), "-k", "Server"]);

        result.ShouldBe(1);
    }

    [Fact]
    public async Task Read_without_a_key_name_fails()
    {
        var result = await Program.Main(["read", "-f", _iniFile, "-s", "Database"]);

        result.ShouldBe(1);
    }

    [Fact]
    public async Task Write_persists_the_new_value()
    {
        var result = await Program.Main(["write", "-f", _iniFile, "-s", "Database", "-k", "Server", "-v", "newhost"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(File.ReadAllText(_iniFile));
    }

    [Fact]
    public async Task Write_can_then_be_read_back()
    {
        (await Program.Main(["write", "-f", _iniFile, "-s", "Cache", "-k", "Size", "-v", "10"])).ShouldBe(0, ErrorText.ToString());
        OutputText.Clear();

        var result = await Program.Main(["read", "-f", _iniFile, "-s", "Cache", "-k", "Size"]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().Trim().ShouldBe("10");
    }

    [Fact]
    public async Task Write_without_a_value_fails_and_leaves_the_file_alone()
    {
        var result = await Program.Main(["write", "-f", _iniFile, "-s", "Database", "-k", "Server"]);

        result.ShouldBe(1);
        File.ReadAllText(_iniFile).ShouldBe(SampleIni);
    }

    [Fact]
    public async Task Write_to_a_missing_file_fails()
    {
        var missing = Path.Combine(_root.FullName, "missing.ini");

        var result = await Program.Main(["write", "-f", missing, "-k", "Server", "-v", "x"]);

        result.ShouldBe(1);
        File.Exists(missing).ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_removes_the_key_and_keeps_the_rest()
    {
        var result = await Program.Main(["delete", "-f", _iniFile, "-s", "Database", "-k", "Server"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(File.ReadAllText(_iniFile));
    }

    [Fact]
    public async Task Delete_of_a_missing_key_fails_and_leaves_the_file_alone()
    {
        var result = await Program.Main(["delete", "-f", _iniFile, "-s", "Database", "-k", "Nope"]);

        result.ShouldBe(1);
        File.ReadAllText(_iniFile).ShouldBe(SampleIni);
    }

    [Fact]
    public async Task Remove_deletes_the_whole_section()
    {
        var result = await Program.Main(["remove", "-f", _iniFile, "-s", "Database"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(File.ReadAllText(_iniFile));
    }

    [Fact]
    public async Task Remove_of_a_missing_section_fails_and_leaves_the_file_alone()
    {
        var result = await Program.Main(["remove", "-f", _iniFile, "-s", "Nope"]);

        result.ShouldBe(1);
        File.ReadAllText(_iniFile).ShouldBe(SampleIni);
    }

    [Fact]
    public async Task Remove_requires_a_section_name()
    {
        var result = await Program.Main(["remove", "-f", _iniFile]);

        result.ShouldBe(1);
        File.ReadAllText(_iniFile).ShouldBe(SampleIni);
    }

    [Fact]
    public async Task Export_writes_csv_to_the_console_by_default()
    {
        var result = await Program.Main(["export", "-f", _iniFile]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Export_writes_csv_to_a_file()
    {
        var output = Path.Combine(_root.FullName, "settings.csv");

        var result = await Program.Main(["export", "-f", _iniFile, "-t", "Csv", "-o", output]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().ShouldBeEmpty();
        File.ReadAllText(output).ShouldBe($"Section,Key,Value{Environment.NewLine},top,global value{Environment.NewLine}Database,Server,localhost{Environment.NewLine}Database,Port,1433{Environment.NewLine}");
    }

    [Fact]
    public async Task Export_does_not_replace_an_existing_file_unless_asked_to()
    {
        var output = Path.Combine(_root.FullName, "settings.csv");
        File.WriteAllText(output, "original");

        (await Program.Main(["export", "-f", _iniFile, "-o", output])).ShouldBe(1);
        File.ReadAllText(output).ShouldBe("original");

        (await Program.Main(["export", "-f", _iniFile, "-o", output, "--overwrite"])).ShouldBe(0, ErrorText.ToString());
        File.ReadAllText(output).ShouldStartWith("Section,Key,Value");
    }

    [Fact]
    public async Task Export_of_an_unsupported_format_fails()
    {
        var result = await Program.Main(["export", "-f", _iniFile, "-t", "Xml"]);

        result.ShouldBe(1);
    }

    [Fact]
    public async Task The_old_positional_command_syntax_is_no_longer_accepted()
    {
        var result = await Program.Main(["Read", "-f", _iniFile, "-s", "Database", "-k", "Server"]);

        result.ShouldBe(1);
    }
}
