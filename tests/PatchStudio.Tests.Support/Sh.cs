// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>The shell test scripts run in: <c>/bin/sh</c>, or on Windows the <c>sh.exe</c> of Git for Windows found beside <c>git.exe</c> on the
/// <c>PATH</c>.</summary>
public static class Sh
{
    private static readonly Lazy<string> Found = new(() => OperatingSystem.IsWindows() ? GitSh() : "/bin/sh");

    /// <summary>The shell's program.</summary>
    public static string Program => Found.Value;

    /// <summary>What starts a script as a program once <see cref="Runnable"/> made it one.</summary>
    /// <param name="script">The script.</param>
    public static string Start(string script) => OperatingSystem.IsWindows() ? script + ".cmd" : script;

    /// <summary>Makes a script started as a program: marked executable, or on Windows started by a <c>.cmd</c> beside it.</summary>
    /// <param name="script">The script.</param>
    /// <returns>What starts it.</returns>
    public static string Runnable(string script)
    {
        if (OperatingSystem.IsWindows())
        {
            File.WriteAllText(Start(script), $"@\"{Program}\" \"{script}\" %*\r\n");
        }
        else
        {
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return Start(script);
    }

    private static string GitSh()
    {
        var shells = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(d => File.Exists(Path.Combine(d, "git.exe")))
            .Select(d => Path.GetFullPath(Path.Combine(d, "..", "bin", "sh.exe")));
        return shells.FirstOrDefault(File.Exists) ?? throw new InvalidOperationException("Test scripts need Git for Windows' sh.exe, and no git.exe on the PATH has one.");
    }
}
