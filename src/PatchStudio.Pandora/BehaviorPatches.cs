// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using Pandora.API.Patch;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Pandora;

/// <summary>The behavior patches a modlist has.</summary>
public static class BehaviorPatches
{
    /// <summary>The code of Pandora's own patch, which every run applies last.</summary>
    internal const string Own = "pandora";

    internal const string NemesisFolder = "Nemesis_Engine/mod";

    internal const string PandoraFolder = "Pandora_Engine/mod";

    /// <summary>Those with what Pandora needs to know of them, by name.</summary>
    public static IReadOnlyList<BehaviorPatch> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        // one in Pandora's format goes before one of the same code in Nemesis'
        return [.. In(data, PandoraFolder, "info.xml").Concat(In(data, NemesisFolder, "info.ini"))
            .Where(p => !p.Code.Equals(Own, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(p => p.Code, StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Code, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The patches in the order a layer applies them, those it leaves out among them.</summary>
    /// <param name="patches">The patches, by name.</param>
    /// <param name="patching">Which the layer applies.</param>
    public static IReadOnlyList<BehaviorPatch> Ordered(IReadOnlyList<BehaviorPatch> patches, BehaviorPatching patching)
    {
        ArgumentNullException.ThrowIfNull(patching);
        var places = (patching.Order ?? []).Index().ToDictionary(o => o.Item, o => o.Index, StringComparer.OrdinalIgnoreCase);
        return [.. patches.OrderBy(p => places.GetValueOrDefault(p.Code, int.MaxValue))];
    }

    /// <summary>The patches a layer applies, in order.</summary>
    /// <param name="patches">As <see cref="Ordered"/> takes them.</param>
    /// <param name="patching">As <see cref="Ordered"/> takes it.</param>
    public static IReadOnlyList<BehaviorPatch> Applied(IReadOnlyList<BehaviorPatch> patches, BehaviorPatching patching)
    {
        ArgumentNullException.ThrowIfNull(patching);
        var off = patching.Off.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. Ordered(patches, patching).Where(p => !off.Contains(p.Code))];
    }

    private static IEnumerable<BehaviorPatch> In(GameData data, string folder, string info)
    {
        foreach (var patch in data.FilesUnder(folder).GroupBy(f => f[(folder.Length + 1)..].Split('/')[0], StringComparer.OrdinalIgnoreCase))
        {
            var place = $"{folder}/{patch.Key}";
            if (InfoOf(data, place, info, patch.First()) is var (real, of) && Told(real) is { } told)
            {
                var mod = data.TryGet(of, out var file) && file.Source.Value is DataFile { Layer.Mod.Name: var from } ? from : null;
                yield return new(told.Code, told.Name, told.Author, mod, place, real);
            }
        }
    }

    // Amethyst leaves out every info.xml, so it is looked for beside another file of the patch too
    private static (string Real, string Of)? InfoOf(GameData data, string place, string info, string other)
    {
        if (data.LoosePath($"{place}/{info}") is { } shown)
        {
            return (shown, $"{place}/{info}");
        }
        var folder = data.LoosePath(other);
        for (var up = other[(place.Length + 1)..].Split('/').Length; folder is not null && up > 0; up--)
        {
            folder = Path.GetDirectoryName(folder);
        }
        var found = folder is null ? null : Directory.EnumerateFiles(folder, info, new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive }).FirstOrDefault();
        return found is null ? null : (found, other);
    }

    private static IModInfo? Told(string real)
    {
        try
        {
            return PatchInfo.Read(new FileInfo(real));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or XmlException)
        {
            return null;
        }
    }
}
