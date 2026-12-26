using ConsoleApplications.Tests.Common;
using Snapshooter.Xunit3;

namespace PrintFormat.Tests;

public partial class OutputTests : BaseOutputTest
{
    public OutputTests() : base(typeof(Program))
    {
    }

    [Fact]
    public async Task Simple_text_with_single_argument()
    {
        var args = new[]
        {
            "Id is {0}",
            "123"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Format_with_multiple_arguments()
    {
        var args = new []
        {
            "{0} = {1}",
            "Key",
            "Value"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    /// <summary>
    /// Alignment is the part before the colon, after a comma (<c>{0,20}</c> right, <c>{0,-20}</c> left) - a
    /// width after the colon (<c>{0:20}</c>) is a format string, which a string argument ignores entirely.
    /// </summary>
    [Fact]
    public async Task Format_with_alignment_pads_the_values()
    {
        var args = new[]
        {
            "[{0,20}][{1,-20}]",
            "right",
            "left"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Format_with_multiple_arguments_including_a_formatted_integer()
    {
        var args = new[]
        {
            "{0,-12} = {1:0,000}",
            "Balance1",
            "1234567"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Format_with_multiple_arguments_including_a_formatted_decimal()
    {
        var args = new[]
        {
            "{0,-12} = {1:0,000.00}",
            "Balance1",
            "12345.67"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Format_with_multiple_arguments_including_a_formatted_date()
    {
        var args = new[]
        {
            "{0,-12} = {1:dd-MM-yyyy}",
            "Balance1",
            "2025-10-27"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }

    [Fact]
    public async Task Format_with_multiple_arguments_including_a_formatted_datetime()
    {
        var args = new[]
        {
            "{0,-12} = {1:dd-MM-yyyy hh:mm:ss.fff}",
            "Balance1",
            "2025-10-27 12:34:56.123"
        };

        // Act
        var result = await Program.Main(args);

        // Assert
        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(OutputText.ToString());
    }
}
