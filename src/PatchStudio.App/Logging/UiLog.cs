// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Logging;

/// <summary>What the window logs of what is done in it.</summary>
internal static partial class UiLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Clicked {Control} in {View}")]
    public static partial void Clicked(this ILogger logger, string control, string view);

    [LoggerMessage(Level = LogLevel.Information, Message = "Turned {Control} {State} in {View}")]
    public static partial void Toggled(this ILogger logger, string control, string state, string view);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Selected {Items} in {Control} in {View}")]
    public static partial void Selected(this ILogger logger, string items, string control, string view);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cleared the selection of {Control} in {View}")]
    public static partial void Unselected(this ILogger logger, string control, string view);

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Window} '{Title}'")]
    public static partial void WindowOpened(this ILogger logger, string window, string? title);

    [LoggerMessage(Level = LogLevel.Information, Message = "Closed {Window} '{Title}'")]
    public static partial void WindowClosed(this ILogger logger, string window, string? title);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Pressed {Keys} on {Control} in {View}")]
    public static partial void Pressed(this ILogger logger, string keys, string control, string view);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Showing the {Panel} panel")]
    public static partial void PanelShown(this ILogger logger, string? panel);

    [LoggerMessage(Level = LogLevel.Information, Message = "Closed the {Panel} panel")]
    public static partial void PanelClosed(this ILogger logger, string? panel);
}
