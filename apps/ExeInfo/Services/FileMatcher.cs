namespace ExeInfo.Services;

/// <param name="FullPath">The full path to the file.</param>
/// <param name="DisplayPath">The file as it is shown in the output: for a file found by a wildcard, the folder as it was typed (if any) and the file name; otherwise as it was typed.</param>
public sealed record MatchedFile(string FullPath, string DisplayPath);

/// <param name="Files">The files found (in file name order, for a wildcard).</param>
/// <param name="Error">Why no files were found - or null if some were.</param>
public sealed record MatchResult(IReadOnlyList<MatchedFile> Files, string? Error)
{
    public static MatchResult Found(IReadOnlyList<MatchedFile> files) => new(files, null);

    public static MatchResult Failed(string error) => new([], error);
}

/// <summary>
/// Finds the files an argument refers to - either a single file, or (if the file name has a <c>*</c> or <c>?</c> in it)
/// every file in a folder that matches. The folder part can have wildcards too, and <c>**</c> stands for any depth of sub folders (<c>bin\**\*.dll</c>).
/// </summary>
public static class FileMatcher
{
    public static bool HasWildcard(string path) => path.IndexOfAny(['*', '?']) >= 0;

    public static MatchResult Match(string argument)
    {
        if (string.IsNullOrWhiteSpace(argument))
            return MatchResult.Failed("No file name given");

        try
        {
            return HasWildcard(argument) ? MatchWildcard(argument) : MatchFile(argument);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException or UnauthorizedAccessException)
        {
            return MatchResult.Failed($"Invalid file name: {argument}");
        }
    }

    /// <summary>
    /// Finds the files for each argument, in turn - each file once, even if more than one argument finds it.
    /// If any argument doesn't find a file, the first such error is returned.
    /// </summary>
    public static MatchResult MatchAll(IEnumerable<string> arguments)
    {
        var files = new List<MatchedFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var argument in arguments)
        {
            var result = Match(argument);
            if (result.Error is not null)
                return result;

            files.AddRange(result.Files.Where(f => seen.Add(f.FullPath)));
        }

        return MatchResult.Found(files);
    }

    private static MatchResult MatchFile(string argument)
    {
        var fullPath = Path.GetFullPath(argument);

        return File.Exists(fullPath)
            ? MatchResult.Found([new MatchedFile(fullPath, argument)])
            : MatchResult.Failed($"File does not exist: {argument}");
    }

    private static MatchResult MatchWildcard(string argument)
    {
        var parts = argument.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]);
        var pattern = parts[^1];
        var folderParts = parts[..^1];

        // The folders up to the first wildcard are the place to start looking from; what follows is matched against the sub folders
        var firstWildcard = Array.FindIndex(folderParts, HasWildcard);
        var rootParts = firstWildcard < 0 ? folderParts : folderParts[..firstWildcard];
        var subFolderPatterns = firstWildcard < 0 ? [] : folderParts[firstWildcard..];

        var typedFolder = firstWildcard < 0
            ? Path.GetDirectoryName(argument) ?? string.Empty
            : string.Join(Path.DirectorySeparatorChar, rootParts);

        var root = typedFolder.Length == 0 && argument.StartsWith(Path.DirectorySeparatorChar) ? typedFolder + Path.DirectorySeparatorChar : typedFolder;
        if (root.EndsWith(':'))
            root += Path.DirectorySeparatorChar;   // "C:" on its own is the current folder on that drive

        var rootFolder = Path.GetFullPath(root.Length == 0 ? "." : root);
        if (!Directory.Exists(rootFolder))
            return MatchResult.Failed($"Folder not found: {typedFolder}");

        var files = new Dictionary<string, MatchedFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in FindFolders(rootFolder, subFolderPatterns))
        {
            foreach (var path in Directory.EnumerateFiles(folder, pattern, Options))
            {
                var relative = Path.GetRelativePath(rootFolder, path);
                files.TryAdd(path, new MatchedFile(path, typedFolder.Length == 0 ? relative : Path.Combine(typedFolder, relative)));
            }
        }

        return files.Count == 0
            ? MatchResult.Failed($"No files match: {argument}")
            : MatchResult.Found(files.Values.OrderBy(f => f.DisplayPath, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static readonly EnumerationOptions Options = new() { IgnoreInaccessible = true };

    /// <summary>
    /// The folders that follow <paramref name="patterns"/> from <paramref name="folder"/>: a pattern with a wildcard matches
    /// the sub folders with that name, and <c>**</c> matches any depth of them (none included).
    /// </summary>
    private static IEnumerable<string> FindFolders(string folder, ReadOnlyMemory<string> patterns)
    {
        if (patterns.Length == 0)
        {
            yield return folder;
            yield break;
        }

        var pattern = patterns.Span[0];
        var rest = patterns[1..];

        if (pattern == "**")
        {
            foreach (var found in FindFolders(folder, rest))
                yield return found;

            foreach (var subFolder in Directory.EnumerateDirectories(folder, "*", Options).Where(d => !IsLink(d)))
                foreach (var found in FindFolders(subFolder, patterns))   // still in the **, so it can go deeper
                    yield return found;
        }
        else if (HasWildcard(pattern))
        {
            foreach (var subFolder in Directory.EnumerateDirectories(folder, pattern, Options))
                foreach (var found in FindFolders(subFolder, rest))
                    yield return found;
        }
        else
        {
            var subFolder = Path.Combine(folder, pattern);
            if (Directory.Exists(subFolder))
                foreach (var found in FindFolders(subFolder, rest))
                    yield return found;
        }
    }

    /// <summary>A junction or symbolic link - not followed by <c>**</c>, as it can lead back to where it started.</summary>
    private static bool IsLink(string folder) => new DirectoryInfo(folder).Attributes.HasFlag(FileAttributes.ReparsePoint);
}
