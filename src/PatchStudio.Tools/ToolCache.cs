// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>The folder a program is run in and keeps things in between runs, held by one PatchStudio at a time.</summary>
public sealed class ToolCache : IDisposable
{
    private const string Runs = "run";

    private readonly FileStream _held;

    private string _run;

    private ToolCache(string root)
    {
        (Root, _run) = (root, Path.Combine(root, Runs));
        _held = new FileStream(Path.Combine(root, "lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private void Start(Func<string, IWindowsHost>? host)
    {
        // what a run that was killed left
        Clean();
        if (Directory.Exists(_run))
        {
            _run += $"-{Guid.NewGuid():N}"[..9];
        }
        if (host is not null)
        {
            Host = host(Root);
        }
    }

    public string Root { get; }

    public IWindowsHost Host { get => field ?? throw new InvalidOperationException("No Windows program runs in it"); private set; }

    /// <param name="root">The folder.</param>
    /// <param name="host">Makes what Windows programs run on, given a folder for what it keeps, the only one they see; null when none runs in it.</param>
    /// <returns>Null while another PatchStudio uses it.</returns>
    /// <exception cref="IOException">It cannot be made.</exception>
    public static ToolCache? Hold(string root, Func<string, IWindowsHost>? host)
    {
        var folder = Directory.CreateDirectory(root).FullName;
        ToolCache? starting = null;
        try
        {
            try
            {
                starting = new(folder);
            }
            catch (IOException)
            {
                return null;
            }
            starting.Start(host);
            var started = starting;
            starting = null;
            return started;
        }
        finally
        {
            starting?.Dispose();
        }
    }

    /// <summary>A folder that goes with this run, empty when it is first asked for.</summary>
    public string Run(string name) => Directory.CreateDirectory(Path.Combine(_run, name)).FullName;

    public void Dispose()
    {
        Clean();
        _held.Dispose();
    }

    private void Clean()
    {
        foreach (var run in Directory.GetDirectories(Root, Runs + "-*").Append(Path.Combine(Root, Runs)))
        {
            StagingFolder.Remove(run);
        }
    }
}
