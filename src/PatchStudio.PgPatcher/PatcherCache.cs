// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>What PGPatcher's runs keep between them, at paths that stay the same, as its quick update goes by the game's folder. Any of it can be made
/// again.</summary>
internal sealed class PatcherCache : IDisposable
{
    private readonly string _root;
    private readonly FileStream _held;

    /// <param name="root">The folder.</param>
    /// <param name="host">Makes what Windows programs run on, given a folder for what it keeps, the only one they see.</param>
    /// <exception cref="PatchFailedException">Another PatchStudio uses it.</exception>
    public PatcherCache(string root, Func<string, IWindowsHost> host)
    {
        _root = Directory.CreateDirectory(root).FullName;
        try
        {
            _held = new FileStream(Path.Combine(_root, "lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            throw new PatchFailedException(PatchFailure.Running);
        }
        // what a run that was killed left
        Clean();
        Host = host(_root);
    }

    public IWindowsHost Host { get; }

    /// <summary>Where the app's own copy of PGPatcher keeps its settings and log.</summary>
    public string App => Path.Combine(_root, "app");

    /// <summary>The records of layers below, as plugins.</summary>
    public string Below => Path.Combine(_root, "below");

    /// <summary>An empty folder that goes with this run.</summary>
    public string Run(string name) => Directory.CreateDirectory(Path.Combine(_root, "run", name)).FullName;

    /// <summary>What PGPatcher kept from its last run for a layer, its own plugins among it.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The layer.</param>
    public string State(Guid project, string layer) => Path.Combine(_root, "state", $"{project:N}-{layer}");

    /// <summary>Copies PGPatcher, which writes beside itself, unless the copy is of that version.</summary>
    /// <returns>The copy's program.</returns>
    public string Copied(PgPatcherProgram program, CancellationToken cancel)
    {
        var (mark, version) = (Path.Combine(_root, "app-copied"), program.Version());
        if (!File.Exists(mark) || File.ReadAllText(mark) != version)
        {
            File.Delete(mark);
            if (Directory.Exists(App))
            {
                Directory.Delete(App, recursive: true);
            }
            foreach (var file in program.Files())
            {
                cancel.ThrowIfCancellationRequested();
                var target = Path.Combine(App, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(Path.Combine(program.Folder, file), target);
            }
            File.WriteAllText(mark, version);
        }
        if (Directory.Exists(Logs))
        {
            Directory.Delete(Logs, recursive: true);
        }
        return Path.Combine(App, Path.GetFileName(program.Path));
    }

    public string Logs => Path.Combine(App, "log");

    public void Dispose()
    {
        Clean();
        _held.Dispose();
    }

    private void Clean()
    {
        var run = Path.Combine(_root, "run");
        if (Directory.Exists(run))
        {
            Directory.Delete(run, recursive: true);
        }
    }
}
