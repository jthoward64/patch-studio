// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Hhs;

/// <summary>The meshes HHS reads for an armor: its addons' world models, both sexes', as the load order leaves the addons.</summary>
internal static class HhsArmors
{
    /// <summary>Each of the armor's addons with its world models.</summary>
    public static IEnumerable<(FormKey Addon, IReadOnlyList<string> Meshes)> Addons(IRecordContext armor, IModlistContext modlist) =>
        armor.Record is not IArmorGetter record ? []
        : record.Armatures.Select(a => a.ArmorAddon.FormKey).Distinct()
            .Select(a => (Addon: a, Record: modlist.Record(a, "ArmorAddon")?.Record as IArmorAddonGetter))
            .Where(a => a.Record is not null)
            .Select(a => (a.Addon, (IReadOnlyList<string>)[.. Meshes(a.Record!)]));

    public static IEnumerable<string> Meshes(IArmorAddonGetter addon) =>
        new[] { addon.WorldModel?.Male?.File, addon.WorldModel?.Female?.File }.OfType<string>().Where(m => m.Length > 0).Select(HhsPaths.Mesh)
            .Distinct(StringComparer.OrdinalIgnoreCase);
}
