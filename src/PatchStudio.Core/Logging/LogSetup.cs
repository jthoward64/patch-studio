// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

public static class LogSetup
{
    /// <summary>
    /// Points <see cref="Log"/> at the writer and, when <see cref="LogFiles.Variable"/> turns it on, a file in <see cref="LogFolder"/>,
    /// at the level <see cref="LogLevels.Variable"/> names; nothing for <see cref="LogLevel.None"/>.
    /// </summary>
    /// <returns>The logging, which the caller disposes on exit to write out what is queued; null when nothing logs.</returns>
    public static IDisposable? Start(TextWriter output, bool debugBuild)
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
        List<(TextWriter, bool)> outputs = [(output, false)];
        if (file is { } f)
        {
            outputs.Add((f.Writer, true));
        }
        var session = new LogSession(level, outputs);
        Log.Factory = session.Factory;
        var log = Log.For("Logging");
        if (file is { } opened)
        {
            log.LoggingTo(opened.Path);
        }
        else if (fileError is not null)
        {
            log.LogFileFailed(LogFolder.Root, fileError);
        }
        return session;
    }
}
