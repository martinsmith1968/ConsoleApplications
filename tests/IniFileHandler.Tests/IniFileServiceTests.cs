using System.Text;
using IniFileHandler.Services;

namespace IniFileHandler.Tests;

public sealed class IniFileServiceTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("IniFileServiceTests");

    public void Dispose() => _root.Delete(true);

    private string WriteFile(string content, Encoding? encoding = null)
    {
        var path = Path.Combine(_root.FullName, Guid.NewGuid().ToString("N") + ".ini");
        File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
        return path;
    }

    private static string Read(string path, string section, string key)
    {
        IniFileService.TryGetValue(IniFileService.ReadFile(path), section, key, out var value).ShouldBeTrue();
        return value!;
    }

    [Fact]
    public void SectionExists_is_true_only_for_a_named_section_that_is_there()
    {
        var data = IniFileService.ReadFile(WriteFile("top=1\r\n[db]\r\nhost=x\r\n"));

        IniFileService.SectionExists(data, "db").ShouldBeTrue();
        IniFileService.SectionExists(data, "web").ShouldBeFalse();
        IniFileService.SectionExists(data, "").ShouldBeFalse();   // the global keys are not a section
    }

    [Fact]
    public void TryUpdateFile_does_not_write_if_nothing_was_changed()
    {
        var path = WriteFile("; odd   layout\r\n\r\n\r\n[db]\r\nhost=x\r\n");
        var before = File.ReadAllBytes(path);

        IniFileService.TryUpdateFile(path, _ => false);

        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public void UpdateFile_can_create_the_file()
    {
        var path = Path.Combine(_root.FullName, "created.ini");

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "x"), createIfMissing: true);

        Read(path, "db", "host").ShouldBe("x");
        File.ReadAllBytes(path).Take(3).ShouldNotBe(new byte[] { 0xEF, 0xBB, 0xBF });   // no byte order mark
    }

    [Fact]
    public void UpdateFile_does_not_create_a_missing_file_unless_asked_to()
    {
        var path = Path.Combine(_root.FullName, "missing.ini");

        Should.Throw<FileNotFoundException>(() => IniFileService.UpdateFile(path, _ => { }));
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public void TryGetValue_finds_a_key_in_a_section()
    {
        var path = WriteFile("[db]\r\nhost=localhost\r\n");

        Read(path, "db", "host").ShouldBe("localhost");
    }

    [Fact]
    public void TryGetValue_finds_a_key_in_the_global_section()
    {
        var path = WriteFile("top=global\r\n[db]\r\nhost=localhost\r\n");

        Read(path, "", "top").ShouldBe("global");
    }

    [Theory]
    [InlineData("db", "nope")]
    [InlineData("nope", "host")]
    [InlineData("", "host")]
    public void TryGetValue_returns_false_for_a_missing_key_or_section(string section, string key)
    {
        var path = WriteFile("[db]\r\nhost=localhost\r\n");

        IniFileService.TryGetValue(IniFileService.ReadFile(path), section, key, out var value).ShouldBeFalse();
        value.ShouldBeNull();
    }

    [Fact]
    public void UpdateFile_changes_an_existing_key_and_keeps_everything_else()
    {
        var path = WriteFile("; a comment\r\n[db]\r\nhost=old\r\nport=1433\r\n");

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"));

        Read(path, "db", "host").ShouldBe("new");
        Read(path, "db", "port").ShouldBe("1433");
        File.ReadAllText(path).ShouldContain("; a comment");
    }

    [Fact]
    public void UpdateFile_adds_a_missing_key_and_a_missing_section()
    {
        var path = WriteFile("[db]\r\nhost=localhost\r\n");

        IniFileService.UpdateFile(path, d =>
        {
            IniFileService.SetValue(d, "db", "port", "1433");
            IniFileService.SetValue(d, "cache", "size", "10");
            IniFileService.SetValue(d, "", "top", "global");
        });

        Read(path, "db", "host").ShouldBe("localhost");
        Read(path, "db", "port").ShouldBe("1433");
        Read(path, "cache", "size").ShouldBe("10");
        Read(path, "", "top").ShouldBe("global");
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void UpdateFile_preserves_the_line_endings(string newLine)
    {
        var path = WriteFile($"[db]{newLine}host=old{newLine}");

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"));

        // Every line break in the file is the original style, and none is the other
        var text = File.ReadAllText(path);
        text.ShouldContain(newLine);
        text.Replace(newLine, "").ShouldNotContain("\n");
        text.Replace(newLine, "").ShouldNotContain("\r");
    }

    [Theory]
    [InlineData("[db]\r\nhost=old\r\nport=1\r\n", "host=new", "port=1")]
    [InlineData("[db]\r\nhost = old\r\nport = 1\r\n", "host = new", "port = 1")]
    public void UpdateFile_preserves_the_assignment_style(string original, string expectedHost, string expectedPort)
    {
        var path = WriteFile(original);

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"));

        File.ReadAllText(path).ShouldBe($"[db]\r\n{expectedHost}\r\n{expectedPort}\r\n");
    }

    [Fact]
    public void UpdateFile_does_not_add_a_blank_line_before_a_leading_comment()
    {
        var path = WriteFile("; comment\r\ntop=1\r\n[db]\r\nhost=old\r\n");

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"));
        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "newer"));

        File.ReadAllText(path).ShouldStartWith("; comment\r\ntop=1");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UpdateFile_preserves_whether_the_file_has_a_byte_order_mark(bool withBom)
    {
        var path = WriteFile("[db]\r\nhost=old\r\n", new UTF8Encoding(withBom));

        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"));

        var bytes = File.ReadAllBytes(path);
        (bytes.Length > 2 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF).ShouldBe(withBom);
    }

    [Fact]
    public void UpdateFile_leaves_the_file_untouched_if_the_update_fails()
    {
        var path = WriteFile("[db]\r\nhost=old\r\n");
        var before = File.ReadAllBytes(path);

        Should.Throw<InvalidOperationException>(() => IniFileService.UpdateFile(path, _ => throw new InvalidOperationException("boom")));

        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public void UpdateFile_gives_up_if_the_file_stays_locked_by_another_process()
    {
        var path = WriteFile("[db]\r\nhost=old\r\n");

        using var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var ex = Should.Throw<IOException>(() => IniFileService.UpdateFile(path, _ => { }, TimeSpan.FromMilliseconds(150)));
        ex.Message.ShouldContain("in use by another process");
    }

    [Fact]
    public async Task UpdateFile_waits_for_a_lock_to_be_released()
    {
        var path = WriteFile("[db]\r\nhost=old\r\n");

        var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var release = Task.Run(() =>
        {
            Thread.Sleep(200);
            locked.Dispose();
        }, TestContext.Current.CancellationToken);

        // Blocks until the task above releases the lock - the thing being tested
        IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "db", "host", "new"), TimeSpan.FromSeconds(5));
        await release;

        Read(path, "db", "host").ShouldBe("new");
    }

    [Fact]
    public void Concurrent_updates_do_not_lose_each_others_changes()
    {
        var path = WriteFile("[keys]\r\n");
        const int count = 30;

        Parallel.For(0, count, i =>
            IniFileService.UpdateFile(path, d => IniFileService.SetValue(d, "keys", $"key{i}", i.ToString()), TimeSpan.FromSeconds(30)));

        for (var i = 0; i < count; i++)
            Read(path, "keys", $"key{i}").ShouldBe(i.ToString());
    }

    [Fact]
    public void RemoveKey_removes_only_that_key()
    {
        var path = WriteFile("[db]\r\nhost=localhost\r\nport=1433\r\n[other]\r\nhost=elsewhere\r\n");

        IniFileService.UpdateFile(path, d => IniFileService.RemoveKey(d, "db", "host").ShouldBeTrue());

        var data = IniFileService.ReadFile(path);
        IniFileService.TryGetValue(data, "db", "host", out _).ShouldBeFalse();
        Read(path, "db", "port").ShouldBe("1433");
        Read(path, "other", "host").ShouldBe("elsewhere");
    }

    [Fact]
    public void RemoveKey_can_remove_a_global_key()
    {
        var path = WriteFile("top=global\r\n[db]\r\nhost=localhost\r\n");

        IniFileService.UpdateFile(path, d => IniFileService.RemoveKey(d, "", "top").ShouldBeTrue());

        IniFileService.TryGetValue(IniFileService.ReadFile(path), "", "top", out _).ShouldBeFalse();
        Read(path, "db", "host").ShouldBe("localhost");
    }

    [Theory]
    [InlineData("db", "nope")]
    [InlineData("nope", "host")]
    public void RemoveKey_returns_false_for_a_missing_key_or_section(string section, string key)
    {
        var data = IniFileService.ReadFile(WriteFile("[db]\r\nhost=localhost\r\n"));

        IniFileService.RemoveKey(data, section, key).ShouldBeFalse();
    }

    [Fact]
    public void RemoveSection_removes_the_section_and_its_keys_only()
    {
        var path = WriteFile("top=global\r\n[db]\r\nhost=localhost\r\nport=1433\r\n[other]\r\nname=x\r\n");

        IniFileService.UpdateFile(path, d => IniFileService.RemoveSection(d, "db").ShouldBeTrue());

        var data = IniFileService.ReadFile(path);
        IniFileService.TryGetValue(data, "db", "host", out _).ShouldBeFalse();
        Read(path, "", "top").ShouldBe("global");
        Read(path, "other", "name").ShouldBe("x");
        File.ReadAllText(path).ShouldNotContain("[db]");
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("")]
    public void RemoveSection_returns_false_for_a_missing_section_and_never_removes_the_global_keys(string section)
    {
        var data = IniFileService.ReadFile(WriteFile("top=global\r\n[db]\r\nhost=localhost\r\n"));

        IniFileService.RemoveSection(data, section).ShouldBeFalse();
        IniFileService.TryGetValue(data, "", "top", out _).ShouldBeTrue();
    }

    [Fact]
    public void GetEntries_lists_global_keys_first_then_each_section_in_file_order()
    {
        var data = IniFileService.ReadFile(WriteFile("top=global\r\n[b]\r\nk2=2\r\nk1=1\r\n[a]\r\nk3=3\r\n[empty]\r\n"));

        IniFileService.GetEntries(data).ShouldBe(
        [
            new IniEntry("", "top", "global"),
            new IniEntry("b", "k2", "2"),
            new IniEntry("b", "k1", "1"),
            new IniEntry("a", "k3", "3"),
        ]);
    }

    [Fact]
    public void ReadFile_throws_for_a_missing_file()
    {
        Should.Throw<FileNotFoundException>(() => IniFileService.ReadFile(Path.Combine(_root.FullName, "missing.ini")));
    }
}
