// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using Avalonia.Logging;
using Microsoft.Extensions.Logging;

namespace PatchStudio.Logging;

/// <summary>Passes what Avalonia logs on to PatchStudio's log, as <c>Avalonia.</c> and its area, a level lower below warnings.</summary>
internal sealed partial class AvaloniaLogSink : ILogSink
{
    public bool IsEnabled(LogEventLevel level, string area) => Logger(area).IsEnabled(Level(level));

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        var log = Logger(area);
        var at = Level(level);
        if (!log.IsEnabled(at))
        {
            return;
        }
        var message = Fill(messageTemplate, propertyValues);
        Logged(log, at, source?.GetType().Name ?? "-", message);
    }

    public static LogLevel Level(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose or LogEventLevel.Debug => LogLevel.Trace,
        LogEventLevel.Information => LogLevel.Debug,
        LogEventLevel.Warning => LogLevel.Warning,
        LogEventLevel.Error => LogLevel.Error,
        _ => LogLevel.Critical,
    };

    /// <summary>Puts the values in the template's placeholders in order, as Avalonia names them only to describe them.</summary>
    public static string Fill(string template, IReadOnlyList<object?> values)
    {
        var filled = new StringBuilder(template.Length);
        var next = 0;
        for (var i = 0; i < template.Length; i++)
        {
            var close = template[i] == '{' ? template.IndexOf('}', i, StringComparison.Ordinal) : -1;
            if (close > i && next < values.Count)
            {
                filled.Append(CultureInfo.InvariantCulture, $"{values[next++]}");
                i = close;
            }
            else
            {
                filled.Append(template[i]);
            }
        }
        return filled.ToString();
    }

    private static ILogger Logger(string area) => Core.Logging.Log.For($"Avalonia.{area}");

    [LoggerMessage(Message = "{Source}: {Message}")]
    private static partial void Logged(ILogger logger, LogLevel level, string source, string message);
}
