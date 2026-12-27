using Spectre.Console.Rendering;

namespace ConsoleApplications.Common.CommandLine;

/// <summary>
/// Renders a sequence of renderables as one, replacing the leading indent of every rendered line.
/// </summary>
/// <remarks>
/// <para>
/// This exists for the two help sections <c>CommonHelpProvider</c> does not write itself - <c>USAGE:</c> and
/// <c>EXAMPLES:</c>. Spectre's own help provider indents both by 4 spaces, through its internal
/// <c>Composer.Tab()</c>, and exposes no setting for it; the only alternative to this would be to clone both
/// methods, which means reproducing how a usage line is assembled from the command path, its required
/// arguments and whether it is a branch.
/// </para>
/// <para>
/// The sequence is rendered as a single renderable because the indent has to be recognised per line, and a
/// line can span several of the renderables in a section.
/// </para>
/// </remarks>
public sealed class ReindentRenderable : IRenderable
{
    private readonly IReadOnlyList<IRenderable> _inner;
    private readonly string _from;
    private readonly string _to;

    /// <param name="inner">The renderables making up the section.</param>
    /// <param name="fromSize">The indent to look for at the start of a line.</param>
    /// <param name="toSize">The indent to replace it with.</param>
    public ReindentRenderable(IReadOnlyList<IRenderable> inner, int fromSize, int toSize)
    {
        _inner = inner;
        _from = new string(' ', fromSize);
        _to = new string(' ', toSize);
    }

    /// <summary>
    /// The widest the section can be, less the whitespace this removes from the front of each line.
    /// </summary>
    public Measurement Measure(RenderOptions options, int maxWidth)
    {
        var measurements = _inner.Select(r => r.Measure(options, maxWidth)).ToList();

        if (measurements.Count == 0)
            return new Measurement(0, 0);

        var reduction = _from.Length - _to.Length;

        return new Measurement(
            Math.Max(measurements.Min(m => m.Min) - reduction, 0),
            Math.Max(measurements.Max(m => m.Max) - reduction, 0));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var atLineStart = true;

        foreach (var segment in _inner.SelectMany(renderable => renderable.Render(options, maxWidth)))
        {
            if (segment.IsLineBreak)
            {
                atLineStart = true;
                yield return segment;
                continue;
            }

            if (segment.IsControlCode || segment.Text.Length == 0)
            {
                yield return segment;
                continue;
            }

            yield return atLineStart && segment.Text.StartsWith(_from, StringComparison.Ordinal)
                ? new Segment(string.Concat(_to, segment.Text.AsSpan(_from.Length)), segment.Style)
                : segment;

            atLineStart = false;
        }
    }
}
