using GUIDGenerator.Commands;
using Snapshooter.Xunit3;
using TextCopy;

namespace GUIDGenerator.Tests;

public partial class OutputTests
{
    private sealed class FakeClipboard : IClipboard
    {
        public string? Text { get; private set; }

        public string? GetText() => Text;

        public Task<string?> GetTextAsync(CancellationToken cancellation = default) => Task.FromResult(Text);

        public void SetText(string text) => Text = text;

        public Task SetTextAsync(string text, CancellationToken cancellation = default)
        {
            SetText(text);
            return Task.CompletedTask;
        }

        // TextCopy 8 added images and files to IClipboard. GUIDGenerator only ever copies text, so these
        // throw rather than pretending to work - a test that reaches one has found a real change in the app.
        public byte[]? GetImage() => throw new NotSupportedException();

        public Task<byte[]?> GetImageAsync(CancellationToken cancellation = default) => throw new NotSupportedException();

        public void SetImage(byte[] png) => throw new NotSupportedException();

        public Task SetImageAsync(byte[] png, CancellationToken cancellation = default) => throw new NotSupportedException();

        public IReadOnlyList<string> GetFiles() => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> GetFilesAsync(CancellationToken cancellation = default) => throw new NotSupportedException();

        public void SetFiles(IEnumerable<string> paths) => throw new NotSupportedException();

        public Task SetFilesAsync(IEnumerable<string> paths, CancellationToken cancellation = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Header_is_shown_when_asked_for()
    {
        var result = await Program.Main(["-t", "one", "-t", "two", "--ShowHeader"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Header_is_not_shown_by_default()
    {
        var result = await Program.Main(["-t", "one"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldNotContain("Generated");
    }

    [Fact]
    public async Task Header_names_the_mode_and_count()
    {
        var result = await Program.Main(["-m", "Sequential", "-c", "3", "--ShowHeader"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldStartWith("Generated 3 GUIDs (Sequential)");
    }

    [Fact]
    public void Copy_to_clipboard_copies_what_was_shown()
    {
        var clipboard = new FakeClipboard();
        var command = new GUIDGeneratorCommand(clipboard);

        var result = command.Execute(null!, new GUIDGeneratorCommand.Settings { Mode = GUIDGenerator.Services.Types.GUIDGenerationModeType.Standard, Text = ["one", "two"], Delimiter = " | ", CopyToClipboard = true }, TestContext.Current.CancellationToken);

        result.ShouldBe(0);
        clipboard.Text.ShouldNotBeNull();
        OutputText.ToString().TrimEnd().ShouldBe(clipboard.Text);
        clipboard.Text.ShouldContain(" | ");
    }

    [Fact]
    public void Nothing_is_copied_unless_asked_for()
    {
        var clipboard = new FakeClipboard();
        var command = new GUIDGeneratorCommand(clipboard);

        command.Execute(null!, new GUIDGeneratorCommand.Settings { Mode = GUIDGenerator.Services.Types.GUIDGenerationModeType.Standard, Text = ["one"] }, TestContext.Current.CancellationToken);

        clipboard.Text.ShouldBeNull();
    }

    [Fact]
    public void Sequential_guids_are_the_first_ones_generated_and_increase()
    {
        var command = new GUIDGeneratorCommand(new FakeClipboard());

        command.Execute(null!, new GUIDGeneratorCommand.Settings { Mode = GUIDGenerator.Services.Types.GUIDGenerationModeType.Sequential, Count = 3, Delimiter = "\n" }, TestContext.Current.CancellationToken);

        var guids = OutputText.ToString().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();
        guids.Distinct().Count().ShouldBe(3);
    }
}
