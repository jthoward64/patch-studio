// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>What PGPatcher's runs keep between them, at paths that stay the same, as its quick update goes by the game's folder. Any of it can be made
/// again.</summary>
/// <param name="root">The folder.</param>
/// <param name="host">As <see cref="ToolCache.Hold"/> takes it.</param>
/// <exception cref="PatchFailedException">Another PatchStudio uses it.</exception>
internal sealed class PatcherCache(string root, Func<string, IWindowsHost> host) : IDisposable
{
    private readonly ToolCache _held = ToolCache.Hold(root, host) ?? throw new PatchFailedException(PatchFailure.Running);

    public IWindowsHost Host => _held.Host;

    /// <summary>Where the app's own copy of PGPatcher keeps its settings and log.</summary>
    public string App => Path.Combine(_held.Root, "app");

    /// <summary>The records of layers below, as plugins.</summary>
    public string Below => Path.Combine(_held.Root, "below");

    /// <summary>An empty folder that goes with this run.</summary>
    public string Run(string name) => _held.Run(name);

    /// <summary>What PGPatcher kept from its last run for a layer, its own plugins among it.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The layer.</param>
    public string State(Guid project, string layer) => Path.Combine(_held.Root, "state", $"{project:N}-{layer}");

    /// <summary>Copies PGPatcher, which writes beside itself, unless the copy is of that version.</summary>
    /// <returns>The copy's program.</returns>
    public string Copied(PgPatcherProgram program, CancellationToken cancel)
    {
        var (mark, version) = (Path.Combine(_held.Root, "app-copied"), program.Version());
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

    public void Dispose() => _held.Dispose();
}
