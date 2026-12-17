// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>Runs tools on a project: hands each its folders, and takes what it leaves in them once it ran to the end. The project is as it was until a
/// layer takes the output.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">Where runs' folders are made.</param>
public sealed class ToolRunner(ProjectSession session, string cache)
{
    /// <param name="tool">The tool.</param>
    /// <param name="again">The layer it ran into before; null for a first run.</param>
    /// <param name="changed">Told the modlist's own files whose size or time changed while it ran, not through its data folder, by their path on disk, once
    /// it stops, whether it ran to the end or not.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It failed.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public ToolOutput Run(ITool tool, string? again = null, Action<IReadOnlyList<string>>? changed = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(tool);
        var inputs = session.NewLayerInputs(again);
        var folder = Directory.CreateDirectory(Path.Combine(cache, "runs", Guid.NewGuid().ToString("N"))).FullName;
        var (files, state) = (LayerFolder.In(session.LayerRoot), LayerFolder.In(session.LayerRoot));
        var (written, kept) = (LayerFiles.None, LayerFiles.None);
        try
        {
            // beside the layer's files, so taking what was written only renames it
            var own = files.Beside("written");
            var (output, left) = (files.Beside("written/output"), state.Beside("written"));
            Restore(again, left);
            using var modlist = tool.SeesModlist ? ModlistFolder.Mount(session.Records.Data, folder, files.Beside("written/copies")) : null;
            var records = Watched(modlist, changed, () => tool.Run(new ToolRun(session, again, folder, modlist?.Folder, output, left, cancel)));
            cancel.ThrowIfCancellationRequested();
            var changes = modlist?.Changes() ?? new FolderChanges(new Dictionary<string, string>(), []);
            var made = new Dictionary<string, string>(changes.Written, StringComparer.OrdinalIgnoreCase);
            foreach (var (path, real) in In(output))
            {
                made[path] = real;
            }
            written = LayerFiles.Take(made, own, files, cancel);
            kept = LayerFiles.Take(In(left), left, state, cancel);
            return new ToolOutput(tool.Name, new LayerRun(tool.Generator, tool.Version, tool.Settings, DateTimeOffset.Now) { Inputs = inputs }, records, written, kept, changes.Deleted);
        }
        finally
        {
            Discard(files, written);
            Discard(state, kept);
            Directory.Delete(folder, recursive: true);
        }
    }

    private static T Watched<T>(ModlistFolder? modlist, Action<IReadOnlyList<string>>? changed, Func<T> run)
    {
        var stamps = new FileStamps(modlist?.Real ?? []);
        try
        {
            return run();
        }
        finally
        {
            changed?.Invoke(stamps.Changed());
        }
    }

    // a file gone from the layer is one the tool makes again
    private void Restore(string? again, string folder)
    {
        if (session.Project.Layers.FirstOrDefault(l => l.Id == again)?.State is not { } last)
        {
            return;
        }
        foreach (var path in last.List.Keys)
        {
            var target = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            last.CopyTo(path, target);
        }
    }

    private static Dictionary<string, string> In(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), StringComparer.OrdinalIgnoreCase);

    private static void Discard(LayerFolder folder, LayerFiles taken)
    {
        if (taken.Count == 0)
        {
            folder.Discard();
        }
    }
}
