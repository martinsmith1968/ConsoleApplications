using Spectre.Console;
using Spectre.Console.Rendering;

namespace ConsoleApplications.Common.CommandLine;

/// <summary>
/// Wraps a renderable and strips trailing whitespace from every rendered line, so that padded
/// containers (e.g. a <see cref="Grid"/>, which pads every row to the full width of its widest row)
/// don't emit blank padding at the end of each line.
/// </summary>
public sealed class TrimTrailingWhitespaceRenderable : IRenderable
{
    private readonly IRenderable _inner;

    public TrimTrailingWhitespaceRenderable(IRenderable inner)
    {
        _inner = inner;
    }

    public Measurement Measure(RenderOptions options, int maxWidth) => _inner.Measure(options, maxWidth);

    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var line = new List<Segment>();

        foreach (var segment in _inner.Render(options, maxWidth))
        {
            if (segment.IsLineBreak)
            {
                foreach (var s in TrimLine(line))
                    yield return s;

                line.Clear();
                yield return segment;
            }
            else
            {
                line.Add(segment);
            }
        }

        foreach (var s in TrimLine(line))
            yield return s;
    }

    private static IEnumerable<Segment> TrimLine(List<Segment> line)
    {
        var end = line.Count;
        while (end > 0 && string.IsNullOrWhiteSpace(line[end - 1].Text) && !line[end - 1].IsControlCode)
            end--;

        for (var i = 0; i < end; i++)
        {
            var segment = line[i];

            yield return i == end - 1 && !segment.IsControlCode
                ? new Segment(segment.Text.TrimEnd(), segment.Style)
                : segment;
        }
    }
}
