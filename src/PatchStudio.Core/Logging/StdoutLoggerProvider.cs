// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>Logs to a writer, standard output in the app, one line per entry.</summary>
public sealed class StdoutLoggerProvider(TextWriter output) : ILoggerProvider
{
    // lines from different threads never interleave
    private readonly Lock _writing = new();

    public ILogger CreateLogger(string categoryName) => new StdoutLogger(categoryName, output, _writing);

    public void Dispose()
    {
    }
}
