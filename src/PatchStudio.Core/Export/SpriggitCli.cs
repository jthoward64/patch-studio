// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Export;

/// <summary>The user's installed Spriggit command line tool, which converts plugins to and from text.</summary>
/// <param name="executable">The tool's path.</param>
public sealed class SpriggitCli(string executable)
{
    public string Executable => executable;

    /// <returns>Null when neither <c>spriggit</c> (the .NET tool) nor <c>Spriggit.CLI</c> is on the PATH.</returns>
    public static SpriggitCli? Find()
    {
        string[] names = OperatingSystem.IsWindows() ? ["spriggit.exe", "Spriggit.CLI.exe"] : ["spriggit", "Spriggit.CLI"];
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        return folders.SelectMany(f => names.Select(n => Path.Combine(f, n))).FirstOrDefault(File.Exists) is { } found ? new SpriggitCli(found) : null;
    }

    /// <summary>Writes the plugin as text into the folder.</summary>
    /// <returns>Why it failed; null when it succeeded.</returns>
    public string? Serialize(string plugin, string folder, GameRelease release) =>
        Run("serialize", "--InputPath", plugin, "--OutputPath", folder, "--GameRelease", release.ToString(), "--PackageName", "Spriggit.Yaml");

    /// <summary>Writes the plugin the folder's text describes.</summary>
    /// <returns>Why it failed; null when it succeeded.</returns>
    public string? Deserialize(string folder, string plugin) => Run("deserialize", "--InputPath", folder, "--OutputPath", plugin);

    private string? Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{executable} did not start");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? null : $"spriggit {arguments[0]} exited with {process.ExitCode}: {(error.Result + output).Trim()}";
    }
}
