// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>The app's logging to its outputs, ended by writing out what is still queued and closing the outputs it owns.</summary>
/// <remarks>A factory leaves the providers given to it undisposed, so this owns them.</remarks>
internal sealed class LogSession : IDisposable
{
    private readonly TextWriterLoggerProvider[] _providers;

    /// <param name="level">The least level logged.</param>
    /// <param name="outputs">Where entries go, each with whether it is closed with the session.</param>
    public LogSession(LogLevel level, IEnumerable<(TextWriter Output, bool Owned)> outputs)
    {
        _providers = [.. outputs.Select(o => new TextWriterLoggerProvider(o.Output, o.Owned))];
        Factory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(level);
            foreach (var provider in _providers)
            {
                builder.AddProvider(provider);
            }
        });
    }

    public ILoggerFactory Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        foreach (var provider in _providers)
        {
            provider.Dispose();
        }
    }
}
