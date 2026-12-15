// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>
/// Equipment and Crafting Overhaul's entry point on a Fallout 4 armor or weapon, as its own RobCo Patcher file gives it: the
/// <c>ECO_HasEntryPoint</c> keyword and the <c>ap_any_ECO_EE</c> attach parent slot its Equipment Enhancement mods attach to.
/// </summary>
internal sealed class EcoEntryPoint(FormKey keyword, FormKey slot) : ITrait
{
    private static readonly ModKey Eco = ModKey.FromFileName("Dank_ECO.esp");

    public TraitInfo Info { get; } = new("ECO_EntryPoint", Strings.EcoEntryPoint, Strings.EcoEntryPointDescription, "ECO", Group: "ECO", GroupName: EcoAmmoFramework.Name);

    /// <returns>The Trait; null when ECO is not loaded.</returns>
    public static EcoEntryPoint? For(IModlistContext modlist)
    {
        var forms = modlist.Keywords.Where(k => k.ModKey == Eco).ToLookup(modlist.KeywordEditorId);
        return forms["ECO_HasEntryPoint"].FirstOrDefault() is { IsNull: false } keyword && forms["ap_any_ECO_EE"].FirstOrDefault() is { IsNull: false } slot
            ? new EcoEntryPoint(keyword, slot)
            : null;
    }

    public bool AppliesTo(IRecordContext record) => record.RecordType is "Armor" or "Weapon" && record.AttachParentSlots is not null;

    public IReadOnlySet<string>? RecordTypes { get; } = new HashSet<string>(["Armor", "Weapon"], StringComparer.Ordinal);

    public bool IsPresent(IRecordContext record) => record.Keywords.Contains(keyword) && record.AttachParentSlots?.Contains(slot) == true;

    public IEnumerable<Edit> Expand(IRecordContext record) =>
    [
        .. record.Keywords.Contains(keyword) ? [] : new[] { new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword))) },
        .. record.AttachParentSlots?.Contains(slot) == true ? [] : new[] { new Edit(record.FormKey, new AddAttachParentSlot(slot)) },
    ];
}
