using ConsoleApplications.Common.Services;
using Shouldly;

namespace ConsoleApplications.Common.Tests.Services;

public sealed class CsvTests
{
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData(" padded ", " padded ")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
    public void Field_is_quoted_only_when_it_needs_to_be(string? value, string expected)
    {
        Csv.Field(value).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void A_record_of_only_an_empty_field_is_quoted_so_it_isnt_mistaken_for_a_blank_line(string? value)
    {
        Csv.Field(value).ShouldBe("\"\"");
    }

    [Theory]
    [InlineData("=1+1", "\"'=1+1\"")]
    [InlineData("+1", "\"'+1\"")]
    [InlineData("-1", "\"'-1\"")]
    [InlineData("@SUM(A1)", "\"'@SUM(A1)\"")]
    [InlineData("=cmd|' /C calc'!A0", "\"'=cmd|' /C calc'!A0\"")]
    [InlineData("\tindented", "\"'\tindented\"")]
    public void A_field_that_looks_like_a_formula_is_written_as_text(string value, string expected)
    {
        // (CsvHelper quotes a field it has escaped, as well as putting the ' in front)
        Csv.Row(["x", value, "y"]).ShouldBe($"x,{expected},y");
    }

    [Fact]
    public void A_formula_that_also_needs_quoting_is_escaped_and_quoted()
    {
        Csv.Row(["x", "=SUM(A1,B1)"]).ShouldBe("x,\"'=SUM(A1,B1)\"");
        Csv.Row(["x", "-say \"hi\""]).ShouldBe("x,\"'-say \"\"hi\"\"\"");
    }

    [Theory]
    [InlineData("a=b")]
    [InlineData("1-2")]
    [InlineData("x+y")]
    [InlineData("me@example.com")]
    [InlineData("0x00001000")]
    [InlineData("'already text")]
    public void A_value_with_those_characters_anywhere_but_the_start_is_left_alone(string value)
    {
        Csv.Row(["x", value]).ShouldBe($"x,{value}");
    }

    [Fact]
    public void The_escaping_applies_to_the_first_field_and_to_every_row()
    {
        Csv.Rows([["=a", "b"], ["c", "-d"]], "\n").ShouldBe("\"'=a\",b\nc,\"'-d\"\n");
    }

    [Fact]
    public void Empty_fields_in_a_longer_record_are_left_empty()
    {
        Csv.Row(["", "x", null, ""]).ShouldBe(",x,,");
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
