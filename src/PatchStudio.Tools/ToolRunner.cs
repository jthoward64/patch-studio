// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using PatchStudio.Core;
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
    /// <param name="log">Given what its programs say as they go; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It failed.</exception>
    /// <exception cref="ProblemException">A file of a layer it is shown is gone or changed.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public ToolOutput Run(ITool tool, string? again = null, Action<IReadOnlyList<string>>? changed = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(tool);
        var records = session.NewLayerInputs(again);
        using var staging = StagingFolder.In(Path.Combine(cache, "runs"));
        var folder = staging.Path;
        var (files, state) = (LayerFolder.In(session.LayerRoot), LayerFolder.In(session.LayerRoot));
        var (written, kept) = (LayerFiles.None, LayerFiles.None);
        try
        {
            // beside the layer's files, so taking what was written only renames it
            var own = files.Beside("written");
            var (output, states) = (files.Beside("written/output"), state.Beside("written"));
            Restore(again, states);
            using var below = new CompositeDisposable();
            PinnedFiles Pinned(LayerFiles layer)
            {
                var pinned = layer.Pin().Unwrap();
                below.Add(pinned);
                return pinned;
            }
            var mine = tool.Shown == ModlistShown.BelowAndOwn && Layer(again) is { } last ? Pinned(last.Files) : null;
            var data = session.Records.Data;
            var plugins = tool.ShowsRecords
                ? BelowPlugins.Write(session.PluginBelow(again, own: mine is not null), [.. data.LoadOrder.Active.Select(p => p.ModKey)], data.Language, Path.Combine(folder, "below")).Select(p => Path.Combine(folder, "below", p)).ToList()
                : [];
            using var modlist = tool.Shown == ModlistShown.None
                ? null
                : ModlistFolder.Mount(
                    data, [.. session.FilesBelow(again).Select(Pinned), .. mine is null ? Array.Empty<PinnedFiles>() : [mine]], folder, files.Beside("written/copies"), plugins);
            var run = new ToolRun(session, again, folder, modlist?.Folder, output, states, cancel) { Plugins = [.. plugins.Select(p => (Path.GetFileName(p), p))], Log = log };
            var stamps = new FileStamps(modlist?.Real ?? []);
            var made = Watched(stamps, changed, () => tool.Run(run));
            cancel.ThrowIfCancellationRequested();
            var changes = modlist?.Changes() ?? new FolderChanges(new Dictionary<string, FolderFile>(), []);
            var left = changes.Written.ToDictionary(w => w.Key, w => new WrittenFile(w.Value.Real, w.Value.Written), StringComparer.OrdinalIgnoreCase);
            var away = changes.Deleted.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (path, (real, file)) in mine?.Files.Where(f => !away.Contains(f.Key)) ?? [])
            {
                left.TryAdd(path, new WrittenFile(real, file.Written));
            }
            foreach (var (path, real) in In(output))
            {
                left[path] = real;
            }
            var taken = tool.Take(run, left);
            made = made with { Actions = [.. made.Actions, .. taken.Actions], Stored = [.. made.Stored, .. taken.Stored] };
            written = LayerFiles.Take(left, own, files, cancel);
            kept = LayerFiles.Take(In(states), states, state, cancel);
            var reads = tool.Reads;
            if (modlist is not null && (ReferenceEquals(reads, ToolReads.Noted) || ReferenceEquals(reads, ToolReads.NotedAndRecords)))
            {
                var noted = ToolReads.Of([modlist.Reads()]);
                reads = ReferenceEquals(reads, ToolReads.Noted) ? noted : noted with { Records = true };
            }
            var inputs = session.FileInputsBelow(reads.Files, reads.Folders, again, stamps.Before) with { Below = reads.Records ? records.Below : null };
            return new ToolOutput(tool.Name, new LayerRun(tool.Generator, tool.Version, tool.Settings, DateTimeOffset.Now) { Inputs = inputs }, made, written, kept, [.. changes.Deleted.Where(d => mine?.Files.ContainsKey(d) != true)]);
        }
        finally
        {
            Discard(files, written);
            Discard(state, kept);
        }
    }

    private RulesLayer? Layer(string? id) => session.Project.Layers.FirstOrDefault(l => l.Id == id);

    private static T Watched<T>(FileStamps stamps, Action<IReadOnlyList<string>>? changed, Func<T> run)
    {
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
        if (Layer(again)?.State is not { } last)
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

    // names differing only in case are one file, as last written
    private static Dictionary<string, WrittenFile> In(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .GroupBy(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(f => f.Key, f => new WrittenFile(f.MaxBy(File.GetLastWriteTimeUtc)!), StringComparer.OrdinalIgnoreCase);

    private static void Discard(LayerFolder folder, LayerFiles taken)
    {
        if (taken.Count == 0)
        {
            folder.Discard();
        }
    }
}
