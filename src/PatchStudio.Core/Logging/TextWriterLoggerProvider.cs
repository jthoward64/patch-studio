// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>Logs to a writer, one line per entry.</summary>
/// <param name="output">Where the entries go.</param>
/// <param name="owned">Whether disposing the provider disposes the writer.</param>
public sealed class TextWriterLoggerProvider(TextWriter output, bool owned = false) : ILoggerProvider
{
    private readonly LogSink _sink = new(output, owned);

    public ILogger CreateLogger(string categoryName) => new TextWriterLogger(categoryName, _sink);

    /// <summary>Writes every entry logged so far.</summary>
    public void Flush() => _sink.Flush();

    public void Dispose() => _sink.Dispose();
}
