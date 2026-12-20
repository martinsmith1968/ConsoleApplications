using ExeInfo.Services;

namespace ExeInfo.Tests;

/// <remarks>All paths here are absolute - another test class changes the current folder.</remarks>
public sealed class FileMatcherTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("FileMatcherTests");

    public FileMatcherTests()
    {
        foreach (var name in new[] { "b.dll", "A.dll", "c.dll", "x.exe", "notes.txt" })
            File.WriteAllText(Path.Combine(_root.FullName, name), name);

        Directory.CreateDirectory(Path.Combine(_root.FullName, "sub"));
        File.WriteAllText(Path.Combine(_root.FullName, "sub", "d.dll"), "d");
        Directory.CreateDirectory(Path.Combine(_root.FullName, "folder.dll"));   // a folder is not a file
    }

    public void Dispose() => _root.Delete(true);

    private string Path_(string name) => Path.Combine(_root.FullName, name);

    private static IReadOnlyList<string> Names(MatchResult result) => result.Files.Select(f => Path.GetFileName(f.FullPath)).ToList();

    [Theory]
    [InlineData("a.dll", false)]
    [InlineData("*.dll", true)]
    [InlineData("a?.dll", true)]
    [InlineData(@"C:\dir\*.dll", true)]
    [InlineData(@"C:\dir\a.dll", false)]
    [InlineData(@"C:\dir\**\a.dll", true)]
    public void HasWildcard_looks_for_star_and_question_mark(string path, bool expected)
    {
        FileMatcher.HasWildcard(path).ShouldBe(expected);
    }

    [Fact]
    public void A_file_without_a_wildcard_is_matched_as_it_was_typed()
    {
        var result = FileMatcher.Match(Path_("x.exe"));

        result.Error.ShouldBeNull();
        result.Files.ShouldHaveSingleItem().DisplayPath.ShouldBe(Path_("x.exe"));
    }

    [Fact]
    public void A_missing_file_is_an_error()
    {
        var result = FileMatcher.Match(Path_("missing.dll"));

        result.Files.ShouldBeEmpty();
        result.Error.ShouldNotBeNull().ShouldContain("File does not exist");
    }

    [Fact]
    public void A_wildcard_matches_every_file_that_fits_in_file_name_order()
    {
        var result = FileMatcher.Match(Path_("*.dll"));

        result.Error.ShouldBeNull();
        Names(result).ShouldBe(["A.dll", "b.dll", "c.dll"]);   // not the folder called folder.dll, and not sub\d.dll
    }

    [Fact]
    public void A_question_mark_matches_a_single_character()
    {
        Names(FileMatcher.Match(Path_("?.dll"))).ShouldBe(["A.dll", "b.dll", "c.dll"]);
        Names(FileMatcher.Match(Path_("?.exe"))).ShouldBe(["x.exe"]);
        FileMatcher.Match(Path_("??.dll")).Error.ShouldNotBeNull();
    }

    [Fact]
    public void A_wildcard_is_shown_with_the_folder_as_it_was_typed()
    {
        var result = FileMatcher.Match(Path_("*.exe"));

        result.Files.Single().DisplayPath.ShouldBe(Path_("x.exe"));
    }

    [Fact]
    public void A_wildcard_that_matches_nothing_is_an_error()
    {
        var result = FileMatcher.Match(Path_("*.zzz"));

        result.Files.ShouldBeEmpty();
        result.Error.ShouldNotBeNull().ShouldContain("No files match");
    }

    [Fact]
    public void A_wildcard_in_a_missing_folder_is_an_error()
    {
        FileMatcher.Match(Path_(@"nowhere\*.dll")).Error.ShouldNotBeNull().ShouldContain("Folder not found");
    }

    [Fact]
    public void A_wildcard_in_the_folder_part_matches_the_folders_that_fit()
    {
        var result = FileMatcher.Match(Path_(@"s*\d.dll"));

        result.Error.ShouldBeNull();
        result.Files.Select(f => f.DisplayPath).ShouldBe([Path_(@"sub\d.dll")]);
        FileMatcher.Match(Path_(@"z*\d.dll")).Error.ShouldNotBeNull().ShouldContain("No files match");
    }

    [Fact]
    public void Two_stars_search_sub_folders_to_any_depth_and_include_the_folder_itself()
    {
        Directory.CreateDirectory(Path_(@"sub\deeper\deepest"));
        File.WriteAllText(Path_(@"sub\deeper\deepest\e.dll"), "e");

        var result = FileMatcher.Match(Path_(@"**\*.dll"));

        result.Error.ShouldBeNull();
        result.Files.Select(f => f.DisplayPath).ShouldBe(
        [
            Path_("A.dll"), Path_("b.dll"), Path_("c.dll"),
            Path_(@"sub\d.dll"), Path_(@"sub\deeper\deepest\e.dll"),
        ]);
    }

    [Fact]
    public void Two_stars_can_be_followed_by_more_folders()
    {
        Directory.CreateDirectory(Path_(@"sub\bin"));
        File.WriteAllText(Path_(@"sub\bin\f.dll"), "f");

        Names(FileMatcher.Match(Path_(@"**\bin\*.dll"))).ShouldBe(["f.dll"]);
    }

    [Fact]
    public void A_file_found_in_more_than_one_way_is_only_listed_once()
    {
        Names(FileMatcher.Match(Path_(@"**\**\d.dll"))).ShouldBe(["d.dll"]);
    }

    [Fact]
    public void Two_stars_in_a_missing_folder_is_an_error()
    {
        FileMatcher.Match(Path_(@"nowhere\**\*.dll")).Error.ShouldNotBeNull().ShouldContain("Folder not found");
    }

    [Fact]
    public void Sub_folders_are_not_searched()
    {
        Names(FileMatcher.Match(Path_("d.*"))).ShouldBeEmpty();
        Names(FileMatcher.Match(Path_(@"sub\*.dll"))).ShouldBe(["d.dll"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_argument_is_an_error(string argument)
    {
        FileMatcher.Match(argument).Error.ShouldNotBeNull();
    }

    [Fact]
    public void MatchAll_goes_through_the_arguments_in_turn_and_finds_each_file_once()
    {
        var result = FileMatcher.MatchAll([Path_("x.exe"), Path_("*.dll"), Path_("A.dll"), Path_("b.DLL")]);

        result.Error.ShouldBeNull();
        Names(result).ShouldBe(["x.exe", "A.dll", "b.dll", "c.dll"]);
    }

    [Fact]
    public void MatchAll_reports_the_first_argument_that_finds_nothing()
    {
        var result = FileMatcher.MatchAll([Path_("*.dll"), Path_("*.zzz"), Path_("missing.dll")]);

        result.Error.ShouldNotBeNull().ShouldContain("*.zzz");
    }
}
