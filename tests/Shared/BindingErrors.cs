// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Avalonia.Logging;

namespace PatchStudio.Tests.Views;

/// <summary>The binding warnings and errors Avalonia logs while it is installed, in place of the app's sink.</summary>
internal sealed class BindingErrors : ILogSink, IDisposable
{
    private readonly ILogSink? _previous = Logger.Sink;
    private readonly ConcurrentQueue<string> _logged = [];

    private BindingErrors() => Logger.Sink = this;

    public IReadOnlyList<string> Logged => [.. _logged];

    public static BindingErrors Capture() => new();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == LogArea.Binding;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            _logged.Enqueue($"{source?.GetType().Name}: {messageTemplate} [{string.Join(", ", propertyValues)}]");
        }
    }

    public void Dispose() => Logger.Sink = _previous;
}
