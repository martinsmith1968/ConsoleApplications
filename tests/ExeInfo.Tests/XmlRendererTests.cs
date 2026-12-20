using System.Xml.Linq;
using ExeInfo.Services;

namespace ExeInfo.Tests;

public sealed class XmlRendererTests
{
    private static InfoTable Imports(params (string Dll, string Function)[] rows)
        => new("Imports", ["DLL", "Function"], rows.Select(r => (IReadOnlyList<string>)[r.Dll, r.Function]).ToList());

    [Fact]
    public void Each_file_has_its_tables_and_each_row_has_a_cell_for_each_column()
    {
        var xml = XDocument.Parse(XmlRenderer.ToXml([new FileReport("a.dll", [Imports(("K.dll", "Exit"), ("U.dll", "Box"))])]));

        xml.Root!.Name.LocalName.ShouldBe("files");

        var file = xml.Root.Elements("file").ShouldHaveSingleItem();
        file.Attribute("name")!.Value.ShouldBe("a.dll");

        var table = file.Elements("table").ShouldHaveSingleItem();
        table.Attribute("title")!.Value.ShouldBe("Imports");

        var rows = table.Elements("row").ToList();
        rows.Count.ShouldBe(2);
        rows[1].Elements("cell").Select(c => (c.Attribute("column")!.Value, c.Value)).ShouldBe([("DLL", "U.dll"), ("Function", "Box")]);
    }

    [Fact]
    public void The_layout_is_the_same_for_several_files()
    {
        var xml = XDocument.Parse(XmlRenderer.ToXml(
        [
            new FileReport("a.dll", [Imports(("K.dll", "Exit"))]),
            new FileReport("b.dll", [Imports(("U.dll", "Box"))]),
        ]));

        xml.Root!.Elements("file").Select(f => f.Attribute("name")!.Value).ShouldBe(["a.dll", "b.dll"]);
    }

    [Fact]
    public void Markup_in_a_value_is_escaped_and_characters_xml_cannot_hold_are_dropped()
    {
        var xml = XmlRenderer.ToXml([new FileReport("a<b>.dll", [Imports(("K&D.dll", "Bo\u0001x"))])]);

        XDocument.Parse(xml).Descendants("cell").Select(c => c.Value).ShouldBe(["K&D.dll", "Box"]);
        xml.ShouldContain("K&amp;D.dll");
    }

    [Fact]
    public void A_file_with_no_tables_is_an_empty_element()
    {
        var xml = XDocument.Parse(XmlRenderer.ToXml([new FileReport("a.dll", [])]));

        xml.Root!.Element("file")!.Elements().ShouldBeEmpty();
    }
}
