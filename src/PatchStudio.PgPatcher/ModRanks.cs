// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.PgPatcher;

/// <summary>The mods as PGPatcher ranks them, whose textures decide how a mesh looks.</summary>
public static class ModRanks
{
    /// <summary>The modlist's mods in mod order, but for those the layer places otherwise.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="placed">The mods placed otherwise, applied in turn; one whose mod, or the other it goes by, is not there is passed over.</param>
    /// <returns>Each mod once, lowest first, and whether it decides anything.</returns>
    public static IReadOnlyList<(string Mod, bool Counts)> Of(GameData data, IReadOnlyList<PlacedMod> placed)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(placed);
        List<string> order = [.. data.Source.Mods.Select(m => m.Name)];
        var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int At(string mod) => order.FindIndex(m => m.Equals(mod, StringComparison.OrdinalIgnoreCase));
        foreach (var mod in placed)
        {
            if (At(mod.Mod) is var from && from < 0)
            {
                continue;
            }
            if (mod.Place == ModPlace.Ignored)
            {
                ignored.Add(mod.Mod);
                continue;
            }
            if (mod.Other is not { } other || At(other) < 0 || other.Equals(mod.Mod, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var name = order[from];
            order.RemoveAt(from);
            order.Insert(At(other) + (mod.Place == ModPlace.Above ? 1 : 0), name);
        }
        return [.. order.Select(m => (m, !ignored.Contains(m)))];
    }
}
