using System.Text.Json;
using System.Xml.Linq;
using DiskSummary.Services;

namespace DiskSummary.Tests;

public class JsonXmlRendererTests
{
    private static readonly DateTime Created = new(2024, 1, 2, 3, 4, 5);
    private static readonly DateTime Modified = new(2024, 5, 6, 7, 8, 9);

    private static readonly FolderSummary[] Folders =
    [
        new("alpha & <omega>", 3072, 4096, Created, Modified),
        new("beta", 0, 0, null, null),
    ];

    [Fact]
    public void Json_is_an_array_with_an_object_for_each_folder()
    {
        using var json = JsonDocument.Parse(JsonRenderer.ToJson(Folders, includeSizeOnDisk: false));

        var items = json.RootElement.EnumerateArray().ToList();
        items.Count.ShouldBe(2);
        items[0].GetProperty("name").GetString().ShouldBe("alpha & <omega>");
        items[0].GetProperty("totalBytes").GetInt64().ShouldBe(3072);
        items[0].GetProperty("created").GetString().ShouldBe("2024-01-02T03:04:05");
        items[0].GetProperty("latestFileModified").GetString().ShouldBe("2024-05-06T07:08:09");
        items[0].TryGetProperty("sizeOnDiskBytes", out _).ShouldBeFalse();
        items[1].GetProperty("created").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public void Json_includes_the_size_on_disk_if_asked()
    {
        using var json = JsonDocument.Parse(JsonRenderer.ToJson(Folders, includeSizeOnDisk: true));

        json.RootElement[0].GetProperty("sizeOnDiskBytes").GetInt64().ShouldBe(4096);
    }

    [Fact]
    public void Xml_has_a_folder_element_for_each_folder_and_escapes_the_name()
    {
        var xml = XDocument.Parse(XmlRenderer.ToXml(Folders, includeSizeOnDisk: false));

        var folders = xml.Root!.Elements("folder").ToList();
        xml.Root.Name.LocalName.ShouldBe("folders");
        folders.Count.ShouldBe(2);
        folders[0].Attribute("name")!.Value.ShouldBe("alpha & <omega>");
        folders[0].Element("totalBytes")!.Value.ShouldBe("3072");
        folders[0].Element("created")!.Value.ShouldBe("2024-01-02T03:04:05");
        folders[0].Element("sizeOnDiskBytes").ShouldBeNull();
        folders[1].Element("created").ShouldBeNull();
    }

    [Fact]
    public void Xml_includes_the_size_on_disk_if_asked()
    {
        var xml = XDocument.Parse(XmlRenderer.ToXml(Folders, includeSizeOnDisk: true));

        xml.Root!.Elements("folder").First().Element("sizeOnDiskBytes")!.Value.ShouldBe("4096");
    }
}
