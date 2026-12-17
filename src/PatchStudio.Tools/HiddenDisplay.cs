// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A display of its own, which nobody sees, for one program with windows; without a compositor that can make one it opens them on the user's.</summary>
/// <remarks>It gets no message bus and a runtime folder of its own: on a private bus the desktop's services start again beside the user's, and take over what
/// those hold.</remarks>
public sealed class HiddenDisplay : IDisposable
{
    private const string Compositor = "kwin_wayland";

    private readonly string _home;
    private readonly string? _runtime;

    /// <param name="folder">An empty folder for what the compositor and the program keep in the user's folders; the caller removes it.</param>
    /// <param name="compositor">The compositor; null for the one on the path.</param>
    public HiddenDisplay(string folder, string? compositor = null)
    {
        _home = folder;
        if (OperatingSystem.IsWindows() || (compositor ?? ProgramPath.Find(Compositor)) is not { } found)
        {
            return;
        }
        Program = found;
        // a socket's path has to be short
        var root = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } mine && Directory.Exists(mine) ? mine : Path.GetTempPath();
        _runtime = Path.Combine(root, $"patchstudio-{Guid.NewGuid():N}"[..20]);
        Directory.CreateDirectory(_runtime, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    /// <summary>The compositor; null when windows open on the user's display.</summary>
    public string? Program { get; }

    /// <summary>The command as it runs on this display. How the program ended is not told; the compositor ends with it.</summary>
    public ToolCommand On(ToolCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (Program is null || _runtime is null || OperatingSystem.IsWindows())
        {
            return command;
        }
        // the compositor takes one program without arguments
        var start = Path.Combine(_runtime, "start");
        File.WriteAllText(start, $"#!/bin/sh\nexec {string.Join(' ', command.Arguments.Prepend(command.Program).Select(Quoted))}\n");
        File.SetUnixFileMode(start, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var environment = new Dictionary<string, string?>(command.Environment)
        {
            ["DISPLAY"] = null,
            ["WAYLAND_DISPLAY"] = null,
            ["DBUS_SESSION_BUS_ADDRESS"] = $"unix:path={_runtime}/no-bus",
            ["XDG_RUNTIME_DIR"] = _runtime,
            ["GDK_BACKEND"] = "wayland",
            ["GTK_USE_PORTAL"] = "0",
            ["NO_AT_BRIDGE"] = "1",
        };
        foreach (var (variable, name) in new[] { ("XDG_CONFIG_HOME", "config"), ("XDG_CACHE_HOME", "cache"), ("XDG_DATA_HOME", "data"), ("XDG_STATE_HOME", "state") })
        {
            environment[variable] = Directory.CreateDirectory(Path.Combine(_home, name)).FullName;
        }
        return new ToolCommand(
            Program,
            ["--virtual", "--width", "1280", "--height", "800", "--no-lockscreen", "--no-global-shortcuts", "--socket", "hidden", "--exit-with-session", start],
            command.Folder)
        {
            Environment = environment,
        };
    }

    public void Dispose()
    {
        if (_runtime is not null && Directory.Exists(_runtime))
        {
            Directory.Delete(_runtime, recursive: true);
        }
    }

    private static string Quoted(string text) => $"'{text.Replace("'", "'\\''", StringComparison.Ordinal)}'";
}
