// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text;

namespace PatchStudio.VirtualFolder;

/// <summary>A virtual folder mounted on a real one, where any program finds it, served by a helper of its own: the app's garbage collection stops every
/// thread of the app, and would wait for ever on one reading a file the app itself had to serve. Unmounted when disposed, and when the app ends however
/// it does.</summary>
public sealed class MountedFolder : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly Process _helper;
    private readonly BinaryWriter _to;
    private readonly BinaryReader _from;
    private readonly StringBuilder _errors = new();
    private readonly Lock _talking = new();
    private bool _disposed;

    private MountedFolder(Process helper, string folder)
    {
        (_helper, Folder) = (helper, folder);
        _to = Messages.Writer(helper.StandardInput.BaseStream);
        _from = Messages.Reader(helper.StandardOutput.BaseStream);
        helper.ErrorDataReceived += (_, line) =>
        {
            lock (_errors)
            {
                _errors.AppendLine(line.Data);
            }
        };
        helper.BeginErrorReadLine();
    }

    internal int HelperId => _helper.Id;

    /// <summary>The folder it is mounted on.</summary>
    public string Folder { get; }

    /// <summary>Mounts files as a folder, and returns once it is there.</summary>
    /// <param name="helper">The helper program.</param>
    /// <param name="folder">The empty folder to mount on.</param>
    /// <param name="copies">An empty folder, outside that one, for the content of files written to; the caller removes it once done with the changes.</param>
    /// <param name="files">Each file's path in the folder and what is behind it.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static MountedFolder Mount(string helper, string folder, string copies, IReadOnlyCollection<(string Path, FolderFile File)> files)
    {
        ArgumentNullException.ThrowIfNull(helper);
        (folder, copies) = (Path.GetFullPath(folder), Path.GetFullPath(copies));
        var mounted = new MountedFolder(Start(helper), folder);
        try
        {
            mounted.Talk(to => Messages.WriteMount(to, folder, copies, files), Answer.Ready);
            return mounted;
        }
        catch
        {
            mounted.Dispose();
            throw;
        }
    }

    /// <summary>What was done to the files so far; what is written is on disk until the folder for copies is removed.</summary>
    /// <exception cref="MountException">The helper stopped.</exception>
    public FolderChanges Changes() => Asked(Messages.AskChanges, Answer.Changes, Messages.ReadChanges);

    /// <summary>What was looked at so far.</summary>
    /// <exception cref="MountException">The helper stopped.</exception>
    public FolderReads Reads() => Asked(Messages.AskReads, Answer.Reads, Messages.ReadReads);

    private T Asked<T>(byte question, Answer answer, Func<BinaryReader, T> read)
    {
        lock (_talking)
        {
            Talk(
                to =>
                {
                    to.Write(question);
                    to.Flush();
                },
                answer);
            return read(_from);
        }
    }

    private static Process Start(string helper)
    {
        var start = new ProcessStartInfo(helper)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(helper)),
        };
        if (AppRuntime.Root is { } root)
        {
            start.Environment[AppRuntime.Variable] = root;
        }
        try
        {
            return Process.Start(start)!;
        }
        catch (System.ComponentModel.Win32Exception failed)
        {
            throw new MountException($"{helper}: {failed.Message}", failed);
        }
    }

    private void Talk(Action<BinaryWriter> say, Answer expected)
    {
        Answer answer;
        try
        {
            say(_to);
            answer = (Answer)_from.ReadByte();
        }
        catch (IOException ended)
        {
            _helper.WaitForExit(Patience);
            Gone();
            lock (_errors)
            {
                throw new MountException(_errors.Length > 0 ? _errors.ToString().Trim() : "The helper stopped.", ended) { Stopped = true };
            }
        }
        if (answer != expected)
        {
            throw new MountException(_from.ReadString()) { NotInstalled = answer == Answer.Missing };
        }
    }

    // the folder it was mounted on is empty again, also where unmounting takes it away
    /// <summary>Whether what mounts folders here is installed: <c>fusermount3</c> on the path on Linux, WinFsp on Windows.</summary>
    public static bool CanMount =>
        OperatingSystem.IsWindows() ? Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\WinFsp", "InstallDir", null) is string
        : OperatingSystem.IsLinux() && (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Any(f => File.Exists(Path.Combine(f, "fusermount3")));

    private void Gone()
    {
        try
        {
            Directory.CreateDirectory(Folder);
        }
        catch (IOException)
        {
            // still there, its mount on the way out
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        try
        {
            _to.Dispose();
        }
        catch (IOException)
        {
            // the helper is gone, and its input with it
        }
        if (!_helper.WaitForExit(Patience))
        {
            _helper.Kill();
            _helper.WaitForExit();
        }
        Gone();
        _from.Dispose();
        _helper.Dispose();
    }
}
