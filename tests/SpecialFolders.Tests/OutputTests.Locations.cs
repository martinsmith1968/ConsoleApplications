using Snapshooter;
using Snapshooter.Xunit3;
using SpecialFolders.Commands;

namespace SpecialFolders.Tests;

/// <summary>
/// Every folder, with fixed paths in place of the machine's (see <see cref="FolderPaths"/>), so the sorting, the filtering and
/// every writer can be snapshotted. (Personal / MyDocuments share a value, so the name shown for it could change - they aren't used.)
/// </summary>
public partial class OutputTests
{
    private static readonly Dictionary<Environment.SpecialFolder, string> FakeFolders = new()
    {
        [Environment.SpecialFolder.Desktop] = @"C:\Fake\Desktop",
        [Environment.SpecialFolder.Favorites] = @"C:\Fake\Favorites",
        [Environment.SpecialFolder.Startup] = @"C:\Fake\Startup",
        [Environment.SpecialFolder.ProgramFiles] = @"C:\Program Files",
        [Environment.SpecialFolder.Windows] = @"C:\Windows",
        [Environment.SpecialFolder.System] = @"C:\Windows\System32",
        [Environment.SpecialFolder.UserProfile] = @"C:\Fake",
    };

    private sealed class FakeFolderScope : IDisposable
    {
        private readonly Func<Environment.SpecialFolder, string> _original = FolderPaths.Resolve;

        public FakeFolderScope() => FolderPaths.Resolve = f => FakeFolders.GetValueOrDefault(f, string.Empty);

        public void Dispose() => FolderPaths.Resolve = _original;
    }

    [Theory]
    [InlineData("Id")]
    [InlineData("Name")]
    [InlineData("Location")]
    public async Task Every_folder_sorted(string sortBy)
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["-s", sortBy, "--HideEmptyLocation"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(sortBy));
    }

    [Fact]
    public async Task Folders_with_no_location_are_listed_unless_hidden()
    {
        using var _ = new FakeFolderScope();

        (await Program.Main(["-s", "Name"])).ShouldBe(0, OutputText.ToString());
        var all = OutputText.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
        OutputText.Clear();

        (await Program.Main(["-s", "Name", "--HideEmptyLocation"])).ShouldBe(0, OutputText.ToString());
        var shown = OutputText.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;

        shown.ShouldBe(FakeFolders.Count);
        all.ShouldBeGreaterThan(shown);
    }

    [Fact]
    public async Task Collapsed_names_are_not_aligned()
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["--HideEmptyLocation", "-c", "-l", "-i"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("Table")]
    [InlineData("Grid")]
    public async Task Every_folder_in_each_writer_with_line_numbers_and_ids(string writer)
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["--HideEmptyLocation", "-w", writer, "-l", "-i", "-s", "Name"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(writer));
    }

    [Fact]
    public async Task One_folder_by_name()
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["Windows"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_folder_name_can_be_in_any_case()
    {
        using var _ = new FakeFolderScope();

        (await Program.Main(["windows"])).ShouldBe(0, OutputText.ToString());

        OutputText.ToString().ShouldContain(@"C:\Windows");
    }

    [Fact]
    public async Task A_folder_with_no_location_shows_its_name_alone()
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["CommonStartup"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().Trim().ShouldBe("CommonStartup");
    }

    [Theory]
    [InlineData("Standard")]
    [InlineData("Table")]
    [InlineData("Grid")]
    public async Task A_folder_with_no_location_can_be_hidden_leaving_nothing_to_show(string writer)
    {
        using var _ = new FakeFolderScope();

        var result = await Program.Main(["CommonStartup", "--HideEmptyLocation", "-w", writer]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldBeEmpty();
    }
}
