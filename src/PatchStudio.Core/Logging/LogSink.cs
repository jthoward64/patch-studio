// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Threading.Channels;

namespace PatchStudio.Core.Logging;

/// <summary>
/// A writer taking whole lines from any thread, written on a thread of its own so logging holds up no caller;
/// lines written once it is disposed are dropped.
/// </summary>
internal sealed class LogSink : IDisposable
{
    private readonly TextWriter _output;
    private readonly bool _owned;
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Lock _writing = new();
    private readonly Thread _writer;
    private bool _disposed;

    /// <param name="output">Where the lines go.</param>
    /// <param name="owned">Whether disposing this disposes the writer.</param>
    public LogSink(TextWriter output, bool owned)
    {
        (_output, _owned) = (output, owned);
        _writer = new Thread(Drain) { IsBackground = true, Name = "Log writer" };
        _writer.Start();
    }

    /// <param name="line">The line.</param>
    /// <param name="now">Writes it before returning, after every line before it, as for a failure the process may not outlive.</param>
    public void WriteLine(string line, bool now = false)
    {
        if (!now)
        {
            _lines.Writer.TryWrite(line);
            return;
        }
        lock (_writing)
        {
            if (_lines.Writer.TryWrite(line))
            {
                WriteQueued();
            }
        }
    }

    /// <summary>Writes every line taken so far.</summary>
    public void Flush()
    {
        lock (_writing)
        {
            WriteQueued();
        }
    }

    public void Dispose()
    {
        _lines.Writer.TryComplete();
        _writer.Join();
        lock (_writing)
        {
            WriteQueued();
            _disposed = true;
            if (_owned)
            {
                _output.Dispose();
            }
        }
    }

    // the dedicated thread may block; nothing else waits on it
    private void Drain()
    {
        while (_lines.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
        {
            Flush();
        }
    }

    // under _writing
    private void WriteQueued()
    {
        if (_disposed)
        {
            return;
        }
        var wrote = false;
        try
        {
            while (_lines.Reader.TryRead(out var line))
            {
                _output.WriteLine(line);
                wrote = true;
            }
            if (wrote)
            {
                _output.Flush();
            }
        }
        catch (Exception e) when (e is ObjectDisposedException or IOException)
        {
            // the writer was closed under it, or its file or pipe went away
            _disposed = true;
        }
    }
}
