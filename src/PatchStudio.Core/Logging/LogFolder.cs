// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Logging;

/// <summary>Where log files go: <c>$XDG_STATE_HOME/PatchStudio/logs</c> (<c>~/.local/state</c> by default), or the local application data folder on Windows.</summary>
public static class LogFolder
{
    public static string Root =>
        OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PatchStudio", "Logs")
            : Path.Combine(Environment.GetEnvironmentVariable("XDG_STATE_HOME") is { Length: > 0 } xdg ? xdg : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "state"), "PatchStudio", "logs");
}
