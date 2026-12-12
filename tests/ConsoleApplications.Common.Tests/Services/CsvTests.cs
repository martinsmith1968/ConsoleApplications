using ConsoleApplications.Common.Services;
using Shouldly;

namespace ConsoleApplications.Common.Tests.Services;

public sealed class CsvTests
{
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData(" padded ", " padded ")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    public void Field_is_quoted_only_when_it_needs_to_be(string? value, string expected)
    {
        Csv.Field(value).ShouldBe(expected);
    }

    [Fact]
    public void Row_joins_the_fields_with_commas()
    {
        Csv.Row(["a", "b,c", null, "d"]).ShouldBe("a,\"b,c\",,d");
    }

    [Fact]
    public void Rows_ends_each_record_with_the_given_line_ending()
    {
        Csv.Rows([["h1", "h2"], ["1", "2"]], "\n").ShouldBe("h1,h2\n1,2\n");
    }

    [Fact]
    public void Rows_uses_the_platform_line_ending_by_default()
    {
        Csv.Rows([["a"]]).ShouldBe($"a{Environment.NewLine}");
    }

    [Fact]
    public void Rows_of_nothing_is_empty()
    {
        Csv.Rows([]).ShouldBe(string.Empty);
    }
}
