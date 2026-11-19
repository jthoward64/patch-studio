// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

public static class LogSetup
{
    /// <summary>Points <see cref="Log"/> at the writer and any attached debugger at the level <see cref="LogLevels.Variable"/> names; nothing for <see cref="LogLevel.None"/>.</summary>
    /// <returns>The factory, which the caller disposes on exit; null when nothing logs.</returns>
    public static ILoggerFactory? Start(TextWriter output, bool debugBuild)
    {
        var level = LogLevels.From(Environment.GetEnvironmentVariable(LogLevels.Variable), debugBuild);
        if (level == LogLevel.None)
        {
            return null;
        }
        var factory = LoggerFactory.Create(builder => builder
            .SetMinimumLevel(level)
            .AddProvider(new TextWriterLoggerProvider(output))
            .AddProvider(new TextWriterLoggerProvider(new DebuggerWriter())));
        Log.Factory = factory;
        return factory;
    }
}
