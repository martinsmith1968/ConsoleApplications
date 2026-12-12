using IniFileHandler.Services;

namespace IniFileHandler.Tests;

public sealed class CsvExporterTests
{
    [Fact]
    public void ToCsv_with_no_entries_is_just_the_header()
    {
        CsvExporter.ToCsv([], "\n").ShouldBe("Section,Key,Value\n");
    }

    [Fact]
    public void ToCsv_writes_a_row_per_entry_in_order()
    {
        var csv = CsvExporter.ToCsv(
            [
                new IniEntry("", "top", "global"),
                new IniEntry("Database", "Server", "localhost"),
                new IniEntry("Database", "Port", "1433"),
            ],
            "\n");

        csv.ShouldBe("Section,Key,Value\n,top,global\nDatabase,Server,localhost\nDatabase,Port,1433\n");
    }

    [Theory]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    [InlineData(" padded ", " padded ")]
    [InlineData("", "")]
    public void ToCsv_quotes_fields_that_need_it(string value, string expectedField)
    {
        CsvExporter.ToCsv([new IniEntry("s", "k", value)], "\n").ShouldBe($"Section,Key,Value\ns,k,{expectedField}\n");
    }

    [Fact]
    public void ToCsv_writes_a_value_that_looks_like_a_formula_as_text()
    {
        var csv = CsvExporter.ToCsv([new IniEntry("s", "k", "=HYPERLINK(\"http://example.com\",\"click\")")], "\n");

        csv.ShouldBe("Section,Key,Value\ns,k,\"'=HYPERLINK(\"\"http://example.com\"\",\"\"click\"\")\"\n");
    }

    [Fact]
    public void ToCsv_uses_the_platform_line_ending_by_default()
    {
        CsvExporter.ToCsv([new IniEntry("s", "k", "v")]).ShouldBe($"Section,Key,Value{Environment.NewLine}s,k,v{Environment.NewLine}");
    }
}
