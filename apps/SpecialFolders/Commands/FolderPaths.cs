namespace SpecialFolders.Commands;

/// <summary>
/// Where the path of a special folder comes from. It is the machine's, which is different everywhere, so a test
/// replaces <see cref="Resolve"/> with a fixed set of paths.
/// </summary>
internal static class FolderPaths
{
    public static Func<Environment.SpecialFolder, string> Resolve { get; set; } = Environment.GetFolderPath;
}
