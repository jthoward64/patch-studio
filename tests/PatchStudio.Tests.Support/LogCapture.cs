// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;

namespace PatchStudio.Tests.Support;

/// <summary>What PatchStudio logs at any level while it is installed, in place of <see cref="Log.Factory"/>.</summary>
public sealed class LogCapture : IDisposable
{
    private readonly StringWriter _output = new();
    [SuppressMessage("Usage", "CA2213", Justification = "put back on dispose; whoever installed it owns it")]
    private readonly ILoggerFactory _previous = Log.Factory;
    private readonly TextWriterLoggerProvider _provider;
    private readonly ILoggerFactory _factory;

    private LogCapture()
    {
        _provider = new TextWriterLoggerProvider(_output);
        _factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(_provider));
        Log.Factory = _factory;
    }

    /// <summary>Everything logged so far.</summary>
    public string Text
    {
        get
        {
            _provider.Flush();
            return _output.ToString();
        }
    }

    public static LogCapture Start() => new();

    public void Dispose()
    {
        Log.Factory = _previous;
        _factory.Dispose();
        _provider.Dispose();
        _output.Dispose();
    }
}
