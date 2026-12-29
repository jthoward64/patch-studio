// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.Synthesis;

/// <summary>A patcher's repository checked out at a commit with the git on the path, kept between runs.</summary>
public static class GitCheckout
{
    /// <summary>Clones the repository once and checks out the commit, or the newest of its default branch.</summary>
    /// <param name="repository">The repository, as git clones it: a URL or a folder.</param>
    /// <param name="commit">The commit; the default branch's newest when null.</param>
    /// <param name="cache">Where checkouts are kept.</param>
    /// <param name="log">Given each git command as it starts, and what it says; null for nowhere.</param>
    /// <param name="cancel">Stops git.</param>
    /// <returns>The checkout and the commit it is at.</returns>
    /// <exception cref="PatcherBuildException">Git is missing or failed, with what it printed.</exception>
    public static (string Folder, string Commit) Fetch(string repository, string? commit, string cache, ToolLog? log = null, CancellationToken cancel = default)
    {
        var folder = Folder(repository, cache);
        // git names the default branch once it has the rest
        if (Fetched(repository, cache) is null)
        {
            using var staging = StagingFolder.In(cache);
            var whole = Path.Combine(staging.Path, "clone");
            log?.Name(staging.Path, ToolFolder.Temp);
            Git(cache, ["clone", "--quiet", "--", repository, whole], null, log, cancel);
            StagingFolder.Remove(folder);
            Directory.Move(whole, folder);
        }
        else
        {
            Git(folder, ["fetch", "--quiet", "origin"], null, log, cancel);
            // the default branch may be another now
            Git(folder, ["remote", "set-head", "origin", "--auto"], null, log, cancel);
        }
        Git(folder, ["checkout", "--quiet", "--force", commit ?? "origin/HEAD"], null, log, cancel);
        var head = "";
        Git(folder, ["rev-parse", "HEAD"], line => head = line.Trim(), null, cancel);
        return (folder, head);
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

    private static void Git(string folder, string[] arguments, Action<string>? said, ToolLog? log, CancellationToken cancel)
    {
        var command = new ToolCommand("git", arguments, folder)
        {
            Environment = new Dictionary<string, string?> { ["GIT_TERMINAL_PROMPT"] = "0", ["GIT_ALLOW_PROTOCOL"] = "file:https:ssh" },
        };
        log?.Add($"git {string.Join(' ', arguments)}");
        int exit;
        string printed;
        try
        {
            (exit, printed) = ToolProcess.Run(
                command,
                answer: said is null ? null : line =>
                {
                    said(line);
                    return null;
                },
                log: log,
                cancel: cancel);
        }
        catch (ToolFailedException missing)
        {
            throw new PatcherBuildException(ToolFailure.NoGit, missing.Message);
        }
        if (exit != 0)
        {
            throw new PatcherBuildException(ToolFailure.GitFailed, printed, arguments[0]);
        }
    }
}
