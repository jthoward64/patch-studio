// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

public static class LogSetup
{
    /// <summary>
    /// Points <see cref="Log"/> at the writer, any attached debugger and, when <see cref="LogFiles.Variable"/> turns it on, a file in <see cref="LogFolder"/>,
    /// at the level <see cref="LogLevels.Variable"/> names; nothing for <see cref="LogLevel.None"/>.
    /// </summary>
    /// <returns>The factory, which the caller disposes on exit; null when nothing logs.</returns>
    public static ILoggerFactory? Start(TextWriter output, bool debugBuild)
    {
        var level = LogLevels.From(Environment.GetEnvironmentVariable(LogLevels.Variable), debugBuild);
        if (level == LogLevel.None)
        {
            return null;
        }
        (TextWriter Writer, string Path)? file = null;
        Exception? fileError = null;
        if (LogFiles.Enabled(Environment.GetEnvironmentVariable(LogFiles.Variable)))
        {
            try
            {
                file = LogFiles.Open(LogFolder.Root, DateTime.Now, Environment.ProcessId);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                fileError = e;
            }
        }
        var factory = LoggerFactory.Create(builder =>
        {
            builder
                .SetMinimumLevel(level)
                .AddProvider(new TextWriterLoggerProvider(output))
                .AddProvider(new TextWriterLoggerProvider(new DebuggerWriter()));
            if (file is { } f)
            {
                builder.AddProvider(new TextWriterLoggerProvider(f.Writer, owned: true));
            }
        });
        Log.Factory = factory;
        var log = Log.For("Logging");
        if (file is { } opened)
        {
            log.LoggingTo(opened.Path);
        }
        else if (fileError is not null)
        {
            log.LogFileFailed(LogFolder.Root, fileError);
        }
        return factory;
    }
}
