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
/// every file in a folder that matches. Wildcards are only supported in the file name, and don't search sub folders.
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
        var typedFolder = Path.GetDirectoryName(argument) ?? string.Empty;
        var pattern = Path.GetFileName(argument);

        if (HasWildcard(typedFolder))
            return MatchResult.Failed($"Wildcards can only be used in the file name, not the folder: {argument}");

        var folder = Path.GetFullPath(typedFolder.Length == 0 ? "." : typedFolder);
        if (!Directory.Exists(folder))
            return MatchResult.Failed($"Folder not found: {typedFolder}");

        var files = Directory.EnumerateFiles(folder, pattern, new EnumerationOptions { IgnoreInaccessible = true })
            .Select(path => new MatchedFile(path, typedFolder.Length == 0 ? Path.GetFileName(path) : Path.Combine(typedFolder, Path.GetFileName(path))))
            .OrderBy(f => f.DisplayPath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return files.Count == 0
            ? MatchResult.Failed($"No files match: {argument}")
            : MatchResult.Found(files);
    }
}
