namespace ExeInfo.Services;

/// <summary>The information asked for about one file.</summary>
/// <param name="FileName">The file, as it is shown in the output.</param>
/// <param name="Tables">The tables of information, in the order they are to be shown.</param>
public sealed record FileReport(string FileName, IReadOnlyList<InfoTable> Tables);
