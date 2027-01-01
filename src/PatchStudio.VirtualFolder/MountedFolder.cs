// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;

namespace PatchStudio.VirtualFolder;

/// <summary>A virtual folder mounted on a real one, where any program finds it, served by a helper of its own: the app's garbage collection stops every
/// thread of the app, and would wait for ever on one reading a file the app itself had to serve. Unmounted when disposed, and when the app ends however
/// it does.</summary>
public sealed class MountedFolder : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private const int Kept = 50;

    private readonly Process _helper;
    private readonly BinaryWriter _to;
    private readonly BinaryReader _from;
    // the helper's last lines, which tell why it stopped
    private readonly Queue<string> _errors = new();
    private readonly Lock _talking = new();
    private bool _disposed;

    private MountedFolder(Process helper, string folder, Action<string>? told)
    {
        (_helper, Folder) = (helper, folder);
        _to = Messages.Writer(helper.StandardInput.BaseStream);
        _from = Messages.Reader(helper.StandardOutput.BaseStream);
        helper.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is not { } said)
            {
                return;
            }
            lock (_errors)
            {
                _errors.Enqueue(said);
                if (_errors.Count > Kept)
                {
                    _errors.Dequeue();
                }
            }
            told?.Invoke(said);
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
    /// <param name="told">Takes each line the helper tells, such as of a request that took long, from any thread.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static MountedFolder Mount(
        string helper, string folder, string copies, IReadOnlyCollection<(string Path, FolderFile File)> files, Action<string>? told = null)
    {
        ArgumentNullException.ThrowIfNull(helper);
        if (!CanMount)
        {
            throw new MountException(OperatingSystem.IsWindows() ? "WinFsp is not installed" : $"{Mounter.Name} is not installed") { NotInstalled = true };
        }
        (folder, copies) = (Path.GetFullPath(folder), Path.GetFullPath(copies));
        var mounted = new MountedFolder(Start(helper), folder, told);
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
                throw new MountException(_errors.Count > 0 ? string.Join(Environment.NewLine, _errors).Trim() : "The helper stopped.", ended) { Stopped = true };
            }
        }
        if (answer != expected)
        {
            throw new MountException(_from.ReadString()) { NotInstalled = answer == Answer.Missing };
        }
    }

    /// <summary>Whether what mounts folders here is installed: <see cref="Mounter"/> on Linux, WinFsp on Windows.</summary>
    public static bool CanMount =>
        OperatingSystem.IsWindows() ? Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\WinFsp", "InstallDir", null) is string
        : OperatingSystem.IsLinux() && Mounter.Installed;

    // the folder it was mounted on is empty again, also where unmounting takes it away
    private void Gone()
    {
        // fusermount3 before 3.15 leaves the folder of a helper that was killed mounted
        if (OperatingSystem.IsLinux() && _helper is { HasExited: true, ExitCode: not 0 })
        {
            Mounter.Unmount(Folder);
        }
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
