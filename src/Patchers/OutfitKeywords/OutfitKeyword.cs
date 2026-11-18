// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>A catalogue keyword as this load order has it.</summary>
/// <param name="EditorId">Its editor ID, which the catalogue's rules name it by.</param>
/// <param name="Trait">The qualified name of the Trait that adds it.</param>
/// <param name="Form">The keyword; null when no loaded plugin defines it.</param>
/// <param name="Group">The catalogue group it is listed in first.</param>
/// <param name="Entry">Its catalogue entry.</param>
/// <param name="Catalogued">Its form as the catalogue gives it; null for one a runtime distributor creates.</param>
internal sealed record OutfitKeyword(string EditorId, string Trait, FormKey? Form, CatalogGroup Group, CatalogKeyword Entry, FormKey? Catalogued)
{
    /// <summary>The plugin that defines it, or whose framework it serves.</summary>
    public ModKey Plugin => ModKey.FromFileName(Entry.Plugin ?? Group.Plugin);

    // groups the Vanilla patcher offers already, so their keywords are its Traits
    private static readonly HashSet<string> VanillaGroups = ["Vanilla", "Survival"];

    public bool Owned => !VanillaGroups.Contains(Group.Name);

    /// <summary>Every catalogue keyword by editor ID; one listed in two groups is kept once.</summary>
    public static IReadOnlyDictionary<string, OutfitKeyword> Resolve(Catalog catalog, IModlistContext modlist, string patcherId)
    {
        var keywords = new Dictionary<string, OutfitKeyword>(StringComparer.Ordinal);
        foreach (var group in catalog.Groups)
        {
            foreach (var entry in group.Keywords)
            {
                var owner = VanillaGroups.Contains(group.Name) ? "vanilla" : patcherId;
                var catalogued = CataloguedForm(entry, group);
                keywords.TryAdd(entry.EditorId, new OutfitKeyword(
                    entry.EditorId, $"{owner}:{entry.EditorId}", Loaded(entry, catalogued, modlist), group, entry, catalogued));
            }
        }
        return keywords;
    }

    /// <summary>A <c>Plugin|0xID</c> reference as the catalogue's type rules write it.</summary>
    public static FormKey? Parse(string reference) =>
        reference.Split('|') is [var plugin, var id] && uint.TryParse(id.Replace("0x", "", StringComparison.OrdinalIgnoreCase), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local)
            ? new FormKey(ModKey.FromFileName(plugin), local)
            : null;

    private static FormKey? CataloguedForm(CatalogKeyword entry, CatalogGroup group) =>
        !entry.Runtime && entry.FormId is { } id ? Parse($"{entry.Plugin ?? group.Plugin}|{id}") : null;

    private static FormKey? Loaded(CatalogKeyword entry, FormKey? catalogued, IModlistContext modlist) =>
        entry.Runtime ? modlist.FindKeyword(entry.EditorId)
        : catalogued is { } key && modlist.KeywordEditorId(key) is not null ? key
        : null;
}
