using System.Text.Json;
using ExeInfo.Services;

namespace ExeInfo.Tests;

public sealed class JsonRendererTests
{
    private static InfoTable Imports(params (string Dll, string Function)[] rows)
        => new("Imports", ["DLL", "Function"], rows.Select(r => (IReadOnlyList<string>)[r.Dll, r.Function]).ToList());

    [Fact]
    public void Each_file_is_an_object_with_its_tables_and_each_row_is_keyed_by_the_column_headings()
    {
        using var json = JsonDocument.Parse(JsonRenderer.ToJson([new FileReport("a.dll", [Imports(("K.dll", "Exit"), ("U.dll", "Box"))])]));

        var files = json.RootElement.EnumerateArray().ToList();
        files.Count.ShouldBe(1);
        files[0].GetProperty("file").GetString().ShouldBe("a.dll");

        var table = files[0].GetProperty("tables")[0];
        table.GetProperty("title").GetString().ShouldBe("Imports");
        table.GetProperty("columns").EnumerateArray().Select(c => c.GetString()).ShouldBe(["DLL", "Function"]);

        var rows = table.GetProperty("rows").EnumerateArray().ToList();
        rows.Count.ShouldBe(2);
        rows[1].GetProperty("DLL").GetString().ShouldBe("U.dll");
        rows[1].GetProperty("Function").GetString().ShouldBe("Box");
    }

    [Fact]
    public void The_layout_is_the_same_for_several_files()
    {
        using var json = JsonDocument.Parse(JsonRenderer.ToJson(
        [
            new FileReport("a.dll", [Imports(("K.dll", "Exit"))]),
            new FileReport("b.dll", [Imports(("U.dll", "Box"))]),
        ]));

        json.RootElement.EnumerateArray().Select(f => f.GetProperty("file").GetString()).ShouldBe(["a.dll", "b.dll"]);
    }

    [Fact]
    public void A_table_with_no_rows_has_an_empty_array()
    {
        using var json = JsonDocument.Parse(JsonRenderer.ToJson([new FileReport("a.dll", [Imports()])]));

        json.RootElement[0].GetProperty("tables")[0].GetProperty("rows").GetArrayLength().ShouldBe(0);
    }
}
