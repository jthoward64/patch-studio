// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The built files of layers switched off, kept where the game does not read them, in a folder of the exported mod for each layer, until the
/// layer is on again.</summary>
public static class DisabledBuilds
{
    /// <summary>The folder's name in the mod's folder.</summary>
    public const string Folder = ".patchstudio-disabled";

    /// <summary>The files put aside for the layer.</summary>
    public static BuiltMod Of(BuiltMod built, string layer)
    {
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(layer);
        // a project someone else made can name its layers anything
        var name = layer.Length is > 0 and < 10 && layer.All(char.IsAsciiDigit) ? layer : "x" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(layer)));
        return new(Path.Combine(built.Folder, Folder, name));
    }

    /// <summary>How many files each layer has built, there or put aside, and their size in bytes, by layer ID.</summary>
    public static IReadOnlyDictionary<string, (int Files, long Size)> Sizes(BuiltMod built)
    {
        ArgumentNullException.ThrowIfNull(built);
        return All(built).Prepend(built).SelectMany(m => m.Parts.Values).GroupBy(p => p.Layer, StringComparer.Ordinal)
            .ToDictionary(l => l.Key, l => (l.Sum(p => p.Files.Count), l.Sum(p => p.Files.Values.Sum(f => f.Size))), StringComparer.Ordinal);
    }

    /// <summary>Deletes a layer's files, there and put aside.</summary>
    /// <returns>A <see cref="BuiltFileEdited"/> for each left, as it was changed since it was built.</returns>
    public static IReadOnlyList<Problem> Clear(BuiltMod built, string layer)
    {
        ArgumentNullException.ThrowIfNull(built);
        lock (BuiltMod.Changing)
        {
            built.Repair();
            var aside = Of(built, layer);
            var edited = built.TakeOut(p => p.Value.Layer == layer).Concat(aside.TakeOut(_ => true).Select(f => Path.GetRelativePath(built.Folder, Path.Combine(aside.Folder, f)))).ToList();
            aside.DropEmpty();
            return [.. edited.Select(f => new BuiltFileEdited(f.Replace('\\', '/')))];
        }
    }

    /// <summary>Puts the files of layers switched off aside and those of layers switched on back.</summary>
    internal static void Settle(BuiltMod built, Project project)
    {
        PutAside(built, project);
        BringBack(built, project);
    }

    /// <summary>Puts the files of layers switched off aside.</summary>
    /// <param name="built">The mod.</param>
    /// <param name="project">The project it is the mod of.</param>
    /// <param name="inTheWay">Paths in the data folder, for only layers with a file at one; null for every layer.</param>
    internal static void PutAside(BuiltMod built, Project project, IReadOnlySet<string>? inTheWay = null)
    {
        lock (BuiltMod.Changing)
        {
            var on = On(project);
            var off = project.Layers.Select(l => l.Id).Where(l => !on.Contains(l)).ToHashSet(StringComparer.Ordinal);
            foreach (var layer in built.Parts.Where(p => off.Contains(p.Value.Layer)).GroupBy(p => p.Value.Layer, StringComparer.Ordinal))
            {
                var moving = layer.ToDictionary(StringComparer.OrdinalIgnoreCase);
                var paths = moving.Values.SelectMany(p => p.Files.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (inTheWay?.Overlaps(paths) == false)
                {
                    continue;
                }
                var aside = Of(built, layer.Key);
                _ = aside.TakeOut(p => !(moving.TryGetValue(p.Key, out var now) && now.Equals(p.Value)) && (moving.ContainsKey(p.Key) || p.Value.Files.Keys.Any(paths.Contains)));
                built.MoveTo(aside, moving);
            }
        }
    }

    /// <summary>Puts the files of layers switched on back, but for those another layer switched on, or something other than an export, has a file in place of.</summary>
    internal static void BringBack(BuiltMod built, Project project)
    {
        if (!Directory.Exists(Path.Combine(built.Folder, Folder)))
        {
            return;
        }
        lock (BuiltMod.Changing)
        {
            var on = On(project);
            foreach (var layer in project.Layers.Where(l => l.Builds && on.Contains(l.Id)))
            {
                var aside = Of(built, layer.Id);
                var parts = aside.Parts.Where(p => !layer.BuildsWhole || p.Value.Recipe == layer.Run?.Built).ToDictionary(StringComparer.OrdinalIgnoreCase);
                if (parts.Count == 0)
                {
                    continue;
                }
                PutAside(built, project, parts.Values.SelectMany(p => p.Files.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase));
                var there = built.Parts;
                var owners = there.SelectMany(p => p.Value.Files.Keys.Select(f => (Path: f, p.Key))).ToDictionary(f => f.Path, f => f.Key, StringComparer.OrdinalIgnoreCase);
                var exported = ExportedFolder.Read(built.Folder);
                bool Fits(string key, string path) => owners.TryGetValue(path, out var owner)
                    ? owner.Equals(key, StringComparison.OrdinalIgnoreCase)
                    : exported.Wrote(path) || !Path.Exists(Path.Combine(built.Folder, path));
                var back = parts.Where(p => (!there.TryGetValue(p.Key, out var now) || now.Equals(p.Value)) && p.Value.Files.Keys.All(f => Fits(p.Key, f)))
                    .ToDictionary(StringComparer.OrdinalIgnoreCase);
                if (back.Count > 0)
                {
                    aside.MoveTo(built, back);
                    exported.Forget(project.Id, back.Values.SelectMany(p => p.Files.Keys));
                }
                aside.DropEmpty();
            }
        }
    }

    /// <summary>Deletes what was put aside for layers the project no longer has, and what was built again since.</summary>
    internal static void Tidy(BuiltMod built, Project project)
    {
        lock (BuiltMod.Changing)
        {
            var on = On(project);
            // an ID is given again once its layer is gone
            var layers = project.Layers.Where(l => l.Builds).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
            var there = built.Parts;
            foreach (var aside in All(built))
            {
                _ = aside.TakeOut(p => !layers.Contains(p.Value.Layer) || (on.Contains(p.Value.Layer) && there.ContainsKey(p.Key)));
                aside.DropEmpty();
            }
        }
    }

    private static HashSet<string> On(Project project) => StackOrder.Layers(project.Stack).Where(l => l.Enabled).Select(l => l.Layer).ToHashSet(StringComparer.Ordinal);

    private static List<BuiltMod> All(BuiltMod built) =>
        Path.Combine(built.Folder, Folder) is var root && Directory.Exists(root) ? [.. Directory.EnumerateDirectories(root).Select(d => new BuiltMod(d))] : [];
}
