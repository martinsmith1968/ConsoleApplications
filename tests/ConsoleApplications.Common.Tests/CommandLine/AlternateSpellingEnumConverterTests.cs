using ConsoleApplications.Common.Attributes;
using ConsoleApplications.Common.Converters;
using Shouldly;

namespace ConsoleApplications.Common.Tests.CommandLine;

public class AlternateSpellingEnumConverterTests
{
    public enum Alignment
    {
        Left = 0,
        Right,
        [AlternateSpelling("Center")]
        Centre,
    }

    [Theory]
    [InlineData("Center", Alignment.Centre)]
    [InlineData("CENTER", Alignment.Centre)]
    [InlineData("Centre", Alignment.Centre)]
    [InlineData("left", Alignment.Left)]
    public void ConvertFrom_accepts_alternate_spelling_and_any_case(string value, Alignment expected)
    {
        var converter = new AlternateSpellingEnumConverter<Alignment>();

        converter.ConvertFrom(null, null, value).ShouldBe(expected);
    }

    [Fact]
    public void ConvertFrom_lists_the_valid_values_for_an_unrecognised_value()
    {
        var converter = new AlternateSpellingEnumConverter<Alignment>();

        var ex = Should.Throw<ArgumentException>(() => converter.ConvertFrom(null, null, "Middle"));

        ex.Message.ShouldContain("'Middle'");
        ex.Message.ShouldContain("Left, Right, Centre");
    }

    [Fact]
    public void CanConvertFrom_accepts_string()
    {
        new AlternateSpellingEnumConverter<Alignment>().CanConvertFrom(null, typeof(string)).ShouldBeTrue();
    }
}

public class GetErrorMessageTests
{
    [Fact]
    public void Adds_back_the_inner_exceptions_explanation()
    {
        var ex = new InvalidOperationException("Failed to convert 'x' to Y.", new ArgumentException("'x' is not valid. Try a."));

        ConsoleApplications.Common.CommandLine.CommonCommandApp.GetErrorMessage(ex)
            .ShouldBe("Failed to convert 'x' to Y. 'x' is not valid. Try a.");
    }

    [Fact]
    public void Leaves_a_message_that_already_lists_the_valid_values_alone()
    {
        var ex = new InvalidOperationException("Failed to convert 'x' to Y. Valid values are 'a'", new ArgumentException("noise"));

        ConsoleApplications.Common.CommandLine.CommonCommandApp.GetErrorMessage(ex)
            .ShouldBe("Failed to convert 'x' to Y. Valid values are 'a'");
    }

    [Fact]
    public void A_rejected_value_is_shown_without_Spectres_generic_wrapper()
    {
        var ex = new InvalidOperationException("Failed to convert 'x' to Nullable`1.", new InvalidArgumentValueException("'x' is not a valid Y. Valid values are: a, b"));

        ConsoleApplications.Common.CommandLine.CommonCommandApp.GetErrorMessage(ex)
            .ShouldBe("'x' is not a valid Y. Valid values are: a, b");
    }
}
