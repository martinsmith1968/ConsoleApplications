using System.Text.Json;
using IniFileHandler.Services;

namespace IniFileHandler.Tests;

public sealed class JsonExporterTests
{
    [Fact]
    public void Each_section_is_an_object_and_the_global_keys_are_under_an_empty_name()
    {
        using var json = JsonDocument.Parse(JsonExporter.ToJson(
        [
            new IniEntry("", "top", "1"),
            new IniEntry("db", "host", "localhost"),
            new IniEntry("db", "port", "1433"),
            new IniEntry("web", "url", "http://x/?a=1&b=2"),
        ]));

        json.RootElement.GetProperty("").GetProperty("top").GetString().ShouldBe("1");
        json.RootElement.GetProperty("db").GetProperty("port").GetString().ShouldBe("1433");
        json.RootElement.GetProperty("web").GetProperty("url").GetString().ShouldBe("http://x/?a=1&b=2");
    }

    [Fact]
    public void A_repeated_key_keeps_its_last_value()
    {
        using var json = JsonDocument.Parse(JsonExporter.ToJson([new IniEntry("db", "k", "first"), new IniEntry("db", "k", "last")]));

        json.RootElement.GetProperty("db").GetProperty("k").GetString().ShouldBe("last");
    }

    [Fact]
    public void No_entries_is_an_empty_object()
    {
        JsonExporter.ToJson([]).Trim().ShouldBe("{}");
    }
}
