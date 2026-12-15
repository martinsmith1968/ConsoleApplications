using System.Globalization;
using System.Text;
using System.Xml;

namespace DiskSummary.Services;

/// <summary>
/// Writes the folder summaries as XML: a <c>folders</c> element with a <c>folder</c> element for each folder, its name an
/// attribute and its sizes and dates elements (a date with none is left out). Sizes are byte counts and dates ISO 8601.
/// </summary>
public static class XmlRenderer
{
    public const string DateFormat = "s";

    public static string ToXml(IEnumerable<FolderSummary> folders, bool includeSizeOnDisk)
    {
        var text = new StringBuilder();

        var settings = new XmlWriterSettings
        {
            Indent = true,
            OmitXmlDeclaration = true,    // written to the console, which has no encoding to declare
            NewLineHandling = NewLineHandling.Replace,
        };

        using (var xml = XmlWriter.Create(text, settings))
        {
            xml.WriteStartElement("folders");

            foreach (var folder in folders)
            {
                xml.WriteStartElement("folder");
                xml.WriteAttributeString("name", folder.Name);
                xml.WriteElementString("totalBytes", folder.TotalBytes.ToString(CultureInfo.InvariantCulture));
                if (includeSizeOnDisk)
                    xml.WriteElementString("sizeOnDiskBytes", folder.SizeOnDiskBytes.ToString(CultureInfo.InvariantCulture));
                if (folder.CreatedDate is { } created)
                    xml.WriteElementString("created", created.ToString(DateFormat, CultureInfo.InvariantCulture));
                if (folder.LatestFileModifiedDate is { } modified)
                    xml.WriteElementString("latestFileModified", modified.ToString(DateFormat, CultureInfo.InvariantCulture));
                xml.WriteEndElement();
            }

            xml.WriteEndElement();
        }

        return text + Environment.NewLine;
    }
}
