// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>The folder a program is run in and keeps things in between runs, held by one PatchStudio at a time.</summary>
public sealed class ToolCache : IDisposable
{
    private readonly FileStream _held;

    private ToolCache(string root, Func<string, IWindowsHost>? host)
    {
        Root = Directory.CreateDirectory(root).FullName;
        _held = new FileStream(Path.Combine(Root, "lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        // what a run that was killed left
        Clean();
        Host = host?.Invoke(Root);
    }

    public string Root { get; }

    public IWindowsHost Host => field ?? throw new InvalidOperationException("No Windows program runs in it");

    /// <param name="root">The folder.</param>
    /// <param name="host">Makes what Windows programs run on, given a folder for what it keeps, the only one they see; null when none runs in it.</param>
    /// <returns>Null while another PatchStudio uses it.</returns>
    public static ToolCache? Hold(string root, Func<string, IWindowsHost>? host)
    {
        try
        {
            return new(root, host);
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>An empty folder that goes with this run.</summary>
    public string Run(string name) => Directory.CreateDirectory(Path.Combine(Root, "run", name)).FullName;

    public void Dispose()
    {
        Clean();
        _held.Dispose();
    }

    private void Clean()
    {
        var run = Path.Combine(Root, "run");
        if (Directory.Exists(run))
        {
            Directory.Delete(run, recursive: true);
        }
    }
}
