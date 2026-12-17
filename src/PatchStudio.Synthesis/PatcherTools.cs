// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;

namespace PatchStudio.Synthesis;

/// <summary>The programs on the path that fetch, build and run Synthesis patchers.</summary>
/// <param name="Sdk">The newest .NET SDK's version; null for none.</param>
/// <param name="Git">Whether there is a git, which only patchers from a repository need.</param>
/// <param name="Fuse">Whether there is a <c>fusermount3</c>, which on Linux mounts the data folder patchers run on.</param>
public sealed record PatcherTools(Version? Sdk, bool Git, bool Fuse)
{
    /// <summary>The oldest .NET SDK, by major version, that builds patchers.</summary>
    public const int NeededSdk = PatcherFramework.Needed;

    /// <summary>Whether the SDK is there and new enough.</summary>
    public bool Builds => Sdk?.Major >= NeededSdk;

    /// <summary>Looks on the path, asking the .NET there for its SDKs.</summary>
    public static PatcherTools Find() => new(PatcherBuild.Sdk() is { } dotnet ? Newest(Listed(dotnet)) : null, OnPath("git") is not null, !OperatingSystem.IsLinux() || OnPath("fusermount3") is not null);

    /// <summary>The newest version <c>dotnet --list-sdks</c> printed, a preview's without its label; null for none.</summary>
    internal static Version? Newest(string listed) =>
        listed.Split('\n').Max(l => Version.TryParse(l.Trim().Split(' ', '-')[0], out var version) ? version : null);

    /// <summary>The program's path; null when no folder on the path holds it.</summary>
    internal static string? OnPath(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(d => Path.Combine(d, OperatingSystem.IsWindows() ? program + ".exe" : program))
            .FirstOrDefault(File.Exists);

    // a dotnet that does not start or fails has no SDK to offer
    private static string Listed(string dotnet)
    {
        try
        {
            using var asked = Process.Start(new ProcessStartInfo(dotnet, ["--list-sdks"]) { RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true })!;
            var error = asked.StandardError.ReadToEndAsync();
            var said = asked.StandardOutput.ReadToEnd();
            asked.WaitForExit();
            _ = error.Result;
            return asked.ExitCode == 0 ? said : "";
        }
        catch (Win32Exception)
        {
            return "";
        }
    }
}
