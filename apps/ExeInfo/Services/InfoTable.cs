namespace ExeInfo.Services;

/// <summary>
/// A table of information about a file: what the readers produce, and what gets rendered (so the readers can be
/// tested without any console output).
/// </summary>
/// <param name="Title">The title shown above the table.</param>
/// <param name="Columns">The column headings.</param>
/// <param name="Rows">The rows - each has a cell for every column.</param>
/// <param name="RightAlignedColumns">The (zero based) indexes of the columns to right align, such as numbers.</param>
public sealed record InfoTable(
    string Title,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyList<int>? RightAlignedColumns = null)
{
    /// <summary>A table of Property / Value rows (the first column's heading can be changed, e.g. to "Algorithm").</summary>
    public static InfoTable PropertyValue(string title, IEnumerable<(string Property, string Value)> rows, string propertyHeading = "Property")
        => new(title, [propertyHeading, "Value"], rows.Select(r => (IReadOnlyList<string>)[r.Property, r.Value]).ToList());
}
