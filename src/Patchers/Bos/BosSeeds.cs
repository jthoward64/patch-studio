// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>What BOS seeds a reference's rolls from: its form ID in game, or its ID and plugin whatever the load order.</summary>
internal sealed class BosSeeds(IModlistContext modlist)
{
    // each active plugin's place in a runtime form ID, up to the first whose header cannot be read
    private readonly Lazy<Dictionary<ModKey, uint>> _indexes = new(() => Indexes(modlist));
    private readonly Lazy<Dictionary<string, string>> _names =
        new(() => modlist.FilesUnder("", nested: false).DistinctBy(f => f, StringComparer.OrdinalIgnoreCase).ToDictionary(f => f, StringComparer.OrdinalIgnoreCase));

    /// <summary>The form's ID in game with the plugins as the load order has them; null when a plugin before its own cannot be read.</summary>
    public uint? RuntimeId(FormKey form) => _indexes.Value.TryGetValue(form.ModKey, out var index) ? index | form.ID : null;

    /// <summary>The forms by their IDs in game; null when one's is not known.</summary>
    public IReadOnlyList<FormKey>? Sorted(IReadOnlyList<FormKey> forms) =>
        forms.All(f => RuntimeId(f) is not null) ? [.. forms.OrderBy(f => RuntimeId(f)!.Value)] : null;

    /// <summary>The seed of a reference's ID and plugin (RNG.cpp:3-19).</summary>
    /// <remarks>Which file a reference another plugin overrides names as its first is not known from the source, so it has a seed only where its
    /// own plugin and the last to change it give the same.</remarks>
    public ulong? OfReference(IRecordContext reference) =>
        Of(reference.FormKey, reference.FormKey.ModKey) is { } own && Of(reference.FormKey, reference.Plugin) == own ? own : null;

    private ulong? Of(FormKey form, ModKey first)
    {
        if (RuntimeId(form) is not { } id || !_indexes.Value.TryGetValue(first, out var index))
        {
            return null;
        }
        var name = (id & 0xFF000000) == 0 ? "Skyrim.esm" : _names.Value.GetValueOrDefault(first.FileName.String, first.FileName.String);
        return Ascii.IsValid(name) ? BoostHash.Combine(BoostHash.Combine(0, id & ~index), Encoding.ASCII.GetBytes(name)) : null;
    }

    private static Dictionary<ModKey, uint> Indexes(IModlistContext modlist)
    {
        var headers = modlist.Plugins.Where(p => p.Active).ToDictionary(p => p.Plugin, p => p.Header);
        Dictionary<ModKey, uint> indexes = [];
        uint full = 0, light = 0;
        foreach (var plugin in modlist.LoadOrder)
        {
            if (headers.GetValueOrDefault(plugin) is not { } header)
            {
                break;
            }
            indexes[plugin] = header.Light ? 0xFE000000 | (light++ << 12) : full++ << 24;
        }
        return indexes;
    }
}
