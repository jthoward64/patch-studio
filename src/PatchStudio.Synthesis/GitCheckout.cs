// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace PatchStudio.Synthesis;

/// <summary>A patcher's repository checked out at a commit with the git on the path, kept between runs.</summary>
public static class GitCheckout
{
    /// <summary>Clones the repository once and checks out the commit, or the newest of its default branch.</summary>
    /// <param name="repository">The repository, as git clones it: a URL or a folder.</param>
    /// <param name="commit">The commit; the default branch's newest when null.</param>
    /// <param name="cache">Where checkouts are kept.</param>
    /// <param name="cancel">Stops git.</param>
    /// <returns>The checkout and the commit it is at.</returns>
    /// <exception cref="PatcherBuildException">Git is missing or failed, with what it printed.</exception>
    public static (string Folder, string Commit) Fetch(string repository, string? commit, string cache, CancellationToken cancel = default)
    {
        var folder = Folder(repository, cache);
        if (!Directory.Exists(Path.Combine(folder, ".git")))
        {
            Directory.CreateDirectory(cache);
            Git(cache, cancel, "clone", "--quiet", repository, folder);
        }
        else
        {
            Git(folder, cancel, "fetch", "--quiet", "origin");
        }
        Git(folder, cancel, "checkout", "--quiet", "--force", commit ?? "origin/HEAD");
        return (folder, Git(folder, cancel, "rev-parse", "HEAD").Trim());
    }

    /// <summary>The commit the kept checkout of the repository last fetched as the default branch's newest, read without running git; null when
    /// there is no checkout or it cannot be read.</summary>
    /// <param name="repository">The repository, as <see cref="Fetch"/> was given it.</param>
    /// <param name="cache">Where checkouts are kept.</param>
    public static string? Fetched(string repository, string cache)
    {
        var git = Path.Combine(Folder(repository, cache), ".git");
        var head = Path.Combine(git, "refs", "remotes", "origin", "HEAD");
        if (!File.Exists(head) || File.ReadAllText(head).Trim() is not { } pointer || !pointer.StartsWith("ref: ", StringComparison.Ordinal))
        {
            return null;
        }
        var name = pointer["ref: ".Length..];
        var loose = Path.Combine(git, name.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(loose))
        {
            return File.ReadAllText(loose).Trim();
        }
        var packed = Path.Combine(git, "packed-refs");
        return File.Exists(packed)
            ? File.ReadLines(packed).Select(l => l.Split(' ', 2)).FirstOrDefault(p => p is [_, var at] && at == name)?[0]
            : null;
    }

    private static string Folder(string repository, string cache) => Path.Combine(cache, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(repository)))[..16]);

    private static string Git(string folder, CancellationToken cancel, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        Process? git;
        try
        {
            git = Process.Start(start);
        }
        catch (System.ComponentModel.Win32Exception missing)
        {
            throw new PatcherBuildException("Git is not on the path", missing.Message);
        }
        using var running = git ?? throw new PatcherBuildException("Git did not start", "");
        using var stop = cancel.Register(() => running.Kill(entireProcessTree: true));
        var said = running.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var failed = running.StandardError.ReadToEndAsync(CancellationToken.None);
        running.WaitForExit();
        cancel.ThrowIfCancellationRequested();
        return running.ExitCode == 0 ? said.Result : throw new PatcherBuildException($"git {arguments[0]} failed", failed.Result);
    }
}
