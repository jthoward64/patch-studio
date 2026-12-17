// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Pandora;

/// <summary>What of a modlist and the layers below a run reads.</summary>
internal static class BehaviorInputs
{
    private const string List = "FNIS_";

    private static readonly string[] Roots = ["Nemesis_Engine/", "Pandora_Engine/", "meshes/"];

    // the meshes it has no use for are most of what a modlist has
    private static readonly string[] Meshes = [".nif", ".tri", ".btr", ".bto", ".btt"];

    /// <summary>Whether a run is shown the file.</summary>
    public static bool Shows(string path) =>
        Roots.Any(r => path.StartsWith(r, StringComparison.OrdinalIgnoreCase)) && !Meshes.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private static readonly ConditionalWeakTable<GameData, Known> Read = [];

    /// <summary>What a run takes of a modlist, read once.</summary>
    /// <param name="Data">The modlist without the mods that hold Pandora's own output.</param>
    /// <param name="Left">Those mods.</param>
    /// <param name="Patches">Its patches, by name.</param>
    public sealed record Known(GameData Data, IReadOnlyList<string> Left, IReadOnlyList<BehaviorPatch> Patches)
    {
        internal ConcurrentDictionary<string, string> Prints { get; } = new(StringComparer.Ordinal);
    }

    public static Known Of(GameData data) => Read.GetValue(data, all =>
    {
        var left = PandoraOutputs.Enabled(all.Source);
        var shown = left.Count == 0 ? all : all.Excluding(left);
        return new(shown, left, BehaviorPatches.Of(shown));
    });

    /// <summary>Another once the patches applied, their files or the animations listed for FNIS change.</summary>
    /// <param name="known">The modlist.</param>
    /// <param name="applied">The patches applied, in order.</param>
    /// <param name="below">The files of the layers below, lowest first.</param>
    public static string Print(Known known, IReadOnlyList<BehaviorPatch> applied, IReadOnlyList<LayerFiles> below)
    {
        var over = below.SelectMany(b => b.List).Where(f => Shows(f.Key)).GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(f => f.Key, f => f.Last().Value.Sha256, StringComparer.OrdinalIgnoreCase);
        return known.Prints.GetOrAdd(
            string.Join('\n', applied.Select(p => p.Code).Concat(over.OrderBy(o => o.Key, StringComparer.OrdinalIgnoreCase).Select(o => $"{o.Key}|{o.Value}"))), _ => Print(known.Data, applied, over));
    }

    private static string Print(GameData data, IReadOnlyList<BehaviorPatch> applied, Dictionary<string, string> over)
    {
        var meshes = data.FilesUnder("meshes").Concat(over.Keys).Where(Shows).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var lists = meshes.Where(m => Path.GetFileName(m).StartsWith(List, StringComparison.OrdinalIgnoreCase)).ToList();
        var listed = lists.Select(FolderOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var text = new StringBuilder();
        foreach (var path in applied.SelectMany(p => data.FilesUnder(p.Folder).Concat(over.Keys.Where(k => k.StartsWith(p.Folder + "/", StringComparison.OrdinalIgnoreCase))).Order(StringComparer.OrdinalIgnoreCase))
            .Concat(lists.Order(StringComparer.OrdinalIgnoreCase)))
        {
            var stamp = data.Stamp(path);
            text.Append(CultureInfo.InvariantCulture, $"{path.ToUpperInvariant()}|{over.GetValueOrDefault(path) ?? $"{stamp?.From}|{stamp?.Stamp}"}\n");
        }
        // for animations it matters only which there are, and which mod's
        foreach (var path in meshes.Where(m => Under(m, listed)).Order(StringComparer.OrdinalIgnoreCase))
        {
            text.Append(CultureInfo.InvariantCulture, $"{path.ToUpperInvariant()}|{over.GetValueOrDefault(path) ?? (data.TryGet(path, out var file) && file.Source.Value is DataFile { Layer.Mod.Name: var mod } ? mod : "")}\n");
        }
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..32];
    }

    private static string FolderOf(string path) => Path.GetDirectoryName(path)!.Replace('\\', '/');

    private static bool Under(string path, HashSet<string> folders)
    {
        for (var folder = FolderOf(path); folder.Length > 0; folder = FolderOf(folder))
        {
            if (folders.Contains(folder))
            {
                return true;
            }
        }
        return false;
    }
}
