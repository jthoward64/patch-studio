// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Logging;

/// <summary>A writer taking whole lines one at a time, from any thread; lines written once it is disposed are dropped.</summary>
/// <param name="output">Where the lines go.</param>
/// <param name="owned">Whether disposing this disposes the writer.</param>
internal sealed class LogSink(TextWriter output, bool owned) : IDisposable
{
    private readonly Lock _writing = new();
    private bool _disposed;

    public void WriteLine(string line)
    {
        lock (_writing)
        {
            if (_disposed)
            {
                return;
            }
            output.WriteLine(line);
            output.Flush();
        }
    }

    public void Dispose()
    {
        lock (_writing)
        {
            _disposed = true;
            if (owned)
            {
                output.Dispose();
            }
        }
    }
}
