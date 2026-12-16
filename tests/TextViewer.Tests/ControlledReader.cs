using System.Threading.Channels;

namespace TextViewer.Tests;

/// <summary>A stand-in for a pipe: reads block until the test <see cref="Push"/>es some text, <see cref="Complete"/>s it (the end of the input) or <see cref="Break"/>s it.</summary>
internal sealed class ControlledReader : TextReader
{
    private readonly Channel<string?> _chunks = Channel.CreateUnbounded<string?>();
    private string _current = "";
    private int _index;

    public void Push(string text) => _chunks.Writer.TryWrite(text);

    /// <summary>The producer has finished</summary>
    public void Complete() => _chunks.Writer.TryComplete();

    /// <summary>The pipe breaks - the next read fails</summary>
    public void Break() => _chunks.Writer.TryWrite(null);

    public override async ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
    {
        while (_index >= _current.Length)
        {
            if (!await _chunks.Reader.WaitToReadAsync(cancellationToken))
                return 0;

            if (!_chunks.Reader.TryRead(out var next))
                continue;

            _current = next ?? throw new IOException("The pipe has been ended");
            _index = 0;
        }

        var count = Math.Min(buffer.Length, _current.Length - _index);
        _current.AsMemory(_index, count).CopyTo(buffer);
        _index += count;

        return count;
    }

    public override int Read(char[] buffer, int index, int count) => ReadAsync(buffer.AsMemory(index, count)).AsTask().GetAwaiter().GetResult();
}
