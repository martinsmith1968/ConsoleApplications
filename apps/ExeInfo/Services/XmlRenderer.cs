using System.Text;
using System.Xml;

namespace ExeInfo.Services;

/// <summary>
/// Writes the information as XML: a <c>files</c> element with a <c>file</c> element for each file (its name an attribute),
/// holding a <c>table</c> element for each table (its title an attribute). A table has a <c>row</c> element for each row,
/// with a <c>cell</c> element for each column - the column heading in a <c>column</c> attribute, as a heading is not always
/// a valid element name. The layout is the same however many files there are, and the values are the text shown.
/// </summary>
public static class XmlRenderer
{
    public static string ToXml(IEnumerable<FileReport> reports)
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
            xml.WriteStartElement("files");

            foreach (var report in reports)
            {
                xml.WriteStartElement("file");
                xml.WriteAttributeString("name", Clean(report.FileName));

                foreach (var table in report.Tables)
                {
                    xml.WriteStartElement("table");
                    xml.WriteAttributeString("title", Clean(table.Title));

                    foreach (var row in table.Rows)
                    {
                        xml.WriteStartElement("row");
                        for (var i = 0; i < table.Columns.Count; i++)
                        {
                            xml.WriteStartElement("cell");
                            xml.WriteAttributeString("column", Clean(table.Columns[i]));
                            xml.WriteString(Clean(row[i]));
                            xml.WriteEndElement();
                        }
                        xml.WriteEndElement();
                    }

                    xml.WriteEndElement();
                }

                xml.WriteEndElement();
            }

            xml.WriteEndElement();
        }

        return text + Environment.NewLine;
    }

    /// <summary>Drops the control characters XML can't hold (a version string in a file can have any in it).</summary>
    private static string Clean(string value)
        => new string(value.Where(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c)).ToArray());
}
