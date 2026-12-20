using System.Text.Json;
using TomlFileHandler.Services;

namespace TomlFileHandler.Tests.Services;

public class TomlExporterTests
{
    private const string Toml = """
        title = "Example"
        count = 3
        ratio = 1.5
        enabled = true
        started = 1979-05-27T07:32:00Z
        notes = "line one\nline two"
        ports = [ 8000, 8001 ]

        [owner]
        name = "Tom"

        [database]
        server = "192.168.1.1"

        [database.limits]
        max = 10

        [[products]]
        name = "Hammer"

        [[products]]
        name = "Nail"
        """;

    private static string Ini(string toml) => TomlExporter.ToIni(TommyTOMLFileService.ReadText(toml)).Replace("\r\n", "\n");

    [Fact]
    public void Json_keeps_the_types_and_the_structure()
    {
        using var json = JsonDocument.Parse(TomlExporter.ToJson(TommyTOMLFileService.ReadText(Toml)));
        var root = json.RootElement;

        root.GetProperty("title").GetString().ShouldBe("Example");
        root.GetProperty("count").GetInt64().ShouldBe(3);
        root.GetProperty("ratio").GetDouble().ShouldBe(1.5);
        root.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        root.GetProperty("ports").EnumerateArray().Select(p => p.GetInt64()).ShouldBe([8000L, 8001L]);
        root.GetProperty("database").GetProperty("limits").GetProperty("max").GetInt64().ShouldBe(10);
        root.GetProperty("products").EnumerateArray().Select(p => p.GetProperty("name").GetString()).ShouldBe(["Hammer", "Nail"]);
    }

    [Fact]
    public void Json_writes_a_date_as_text_in_its_toml_form()
    {
        using var json = JsonDocument.Parse(TomlExporter.ToJson(TommyTOMLFileService.ReadText(Toml)));

        json.RootElement.GetProperty("started").GetString().ShouldBe("1979-05-27T07:32:00Z");
    }

    [Fact]
    public void Json_writes_infinity_and_nan_as_text()
    {
        using var json = JsonDocument.Parse(TomlExporter.ToJson(TommyTOMLFileService.ReadText("a = inf\nb = nan\n")));

        json.RootElement.GetProperty("a").ValueKind.ShouldBe(JsonValueKind.String);
        json.RootElement.GetProperty("b").ValueKind.ShouldBe(JsonValueKind.String);
    }

    [Fact]
    public void Ini_has_the_top_level_values_first_then_a_section_for_each_table()
    {
        var ini = Ini("title = \"Example\"\ncount = 3\n\n[database]\nserver = \"a\"\n\n[database.limits]\nmax = 10\n\n[owner]\nname = \"Tom\"\n");

        ini.ShouldBe("title=Example\ncount=3\n\n[database]\nserver=a\n\n[database.limits]\nmax=10\n\n[owner]\nname=Tom\n");
    }

    [Fact]
    public void Ini_writes_an_array_as_indexed_keys()
    {
        Ini("ports = [ 8000, 8001 ]\n").ShouldBe("ports[0]=8000\nports[1]=8001\n");
    }

    [Fact]
    public void Ini_writes_an_array_of_tables_as_indexed_sections()
    {
        var ini = Ini("[[products]]\nname = \"Hammer\"\n\n[[products]]\nname = \"Nail\"\n");

        ini.ShouldBe("[products[0]]\nname=Hammer\n\n[products[1]]\nname=Nail\n");
    }

    [Fact]
    public void Ini_writes_values_in_a_form_that_reads_back()
    {
        var ini = Ini("enabled = true\nratio = 1.5\nnotes = \"line one\\nline two\"\n");

        ini.ShouldBe("enabled=true\nratio=1.5\nnotes=line one\\nline two\n");
    }

    [Fact]
    public void Ini_keeps_an_empty_section()
    {
        Ini("[empty]\n").ShouldBe("[empty]\n");
    }

    [Fact]
    public void An_empty_document_exports_as_nothing_in_ini_and_an_empty_object_in_json()
    {
        var table = TommyTOMLFileService.ReadText(string.Empty);

        TomlExporter.ToIni(table).ShouldBeEmpty();
        TomlExporter.ToJson(table).Trim().ShouldBe("{}");
    }
}
