// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;

namespace PatchStudio.VirtualFolder;

/// <summary><c>fusermount3</c>, which mounts and unmounts folders on Linux: the system's own, run on the host from inside a Flatpak.</summary>
public static class Mounter
{
    /// <summary>The program's name.</summary>
    public const string Name = "fusermount3";

    private const string Socket = "_FUSE_COMMFD";
    private const string Sandbox = "/.flatpak-info";
    private const string HostPrograms = "/run/host/usr/bin";

    /// <summary>Whether this runs inside a Flatpak.</summary>
    public static bool InFlatpak => File.Exists(Sandbox);

    /// <summary>Whether the program is installed.</summary>
    public static bool Installed => Found(InFlatpak, Environment.GetEnvironmentVariable("PATH"), HostPrograms);

    /// <summary>Starts the program with these arguments, its output redirected.</summary>
    /// <param name="socket">The socket it hands the device over, inherited by what is started; null when it is not mounting.</param>
    /// <param name="arguments">The program's arguments.</param>
    public static ProcessStartInfo Command(int? socket, params IEnumerable<string> arguments) =>
        Command(InFlatpak ? AppFolder(File.ReadLines(Sandbox)) : null, socket, arguments);

    /// <summary>Takes a mounted folder away at once, also from who still has files in it open; does nothing to one that is not mounted.</summary>
    /// <param name="folder">The folder.</param>
    public static void Unmount(string folder)
    {
        if (!Installed)
        {
            return;
        }
        using var unmounter = Process.Start(Command(null, "-u", "-z", "--", folder))!;
        unmounter.WaitForExit();
    }

    internal static bool Found(bool onHost, string? path, string hostPrograms) =>
        onHost ? File.Exists(Path.Combine(hostPrograms, Name)) : (path ?? "").Split(Path.PathSeparator).Any(f => f.Length > 0 && File.Exists(Path.Combine(f, Name)));

    /// <summary>Where the host has the sandbox's <c>/app</c>, as the sandbox's description tells.</summary>
    internal static string AppFolder(IEnumerable<string> description) =>
        description.First(l => l.StartsWith("app-path=", StringComparison.Ordinal))["app-path=".Length..];

    /// <param name="app">The host's folder of the Flatpak this runs in; null outside one.</param>
    /// <param name="socket">As above.</param>
    /// <param name="arguments">As above.</param>
    internal static ProcessStartInfo Command(string? app, int? socket, IEnumerable<string> arguments)
    {
        var onHost = app is not null;
        var given = socket?.ToString(CultureInfo.InvariantCulture);
        // the host lacks the sandbox's working folder
        string[] host = !onHost ? [] : given is null ? ["--host", "--directory=/", Name] : ["--host", "--directory=/", $"--forward-fd={given}", $"{app}/bin/patchstudio-mounter", given, Name];
        var start = new ProcessStartInfo(onHost ? "flatpak-spawn" : Name, [.. host, .. arguments])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        if (!onHost && given is not null)
        {
            start.Environment[Socket] = given;
        }
        return start;
    }
}
