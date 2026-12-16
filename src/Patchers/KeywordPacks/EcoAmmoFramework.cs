// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>
/// Equipment and Crafting Overhaul's ammo conversions: premade <c>mod_ECO_W_AC_*</c> object mods, one per caliber, whose Ammo and NPCAmmoList
/// properties an ammo mod fills, and whose recipes stay hidden until the globals they test are set.
/// </summary>
internal sealed class EcoAmmoFramework(IModlistContext modlist)
{
    public static readonly ModKey Eco = ModKey.FromFileName("Dank_ECO.esp");

    public const string Name = "Equipment and Crafting Overhaul";

    private static readonly string[] GlobalTypes = ["GlobalFloat", "GlobalShort", "GlobalInt"];

    private readonly Lazy<ILookup<FormKey, RecordCondition>> _conditions = new(() =>
        (modlist.FormsOf("ConstructibleObject") ?? []).Where(f => f.ModKey == Eco).Select(f => modlist.Record(f, "ConstructibleObject")).OfType<IRecordContext>()
            .Select(LoadOrderRecords.Of)
            .Where(r => r.Link(RecordLink.CreatedObject) is not null)
            .SelectMany(r => (r.Conditions ?? []).Select(c => (Created: r.Link(RecordLink.CreatedObject)!.Value, Condition: c)))
            .ToLookup(c => c.Created, c => c.Condition));

    // each ammunition's list, by the load order's weapons that fire it
    private readonly Lazy<Dictionary<FormKey, FormKey>> _npcLists = new(() =>
        (modlist.FormsOf("Weapon") ?? []).Select(f => modlist.Record(f, "Weapon")).OfType<IRecordContext>().Select(LoadOrderRecords.Of)
            .Select(w => (Ammo: w.Link(RecordLink.Ammo), List: w.Link(RecordLink.NpcAmmoList)))
            .Where(w => w.Ammo is not null && w.List is not null)
            .GroupBy(w => w.Ammo!.Value)
            .ToDictionary(g => g.Key, g => g.GroupBy(w => w.List!.Value).OrderByDescending(l => l.Count()).ThenBy(l => l.Key.ToString(), StringComparer.Ordinal).First().Key));

    /// <returns>The conversions; empty when ECO is not loaded.</returns>
    public IReadOnlyList<EcoAmmoConversion> Conversions() =>
        !modlist.IsActive(Eco)
            ? []
            : [.. (modlist.FormsOf("WeaponModification") ?? []).Where(f => f.ModKey == Eco)
                .Select(f => modlist.Record(f, "WeaponModification")).OfType<IRecordContext>()
                .Where(r => r.Record.EditorID?.StartsWith("mod_ECO_W_AC_", StringComparison.Ordinal) == true && Ammo(r) is not null)
                .OrderBy(r => r.Name ?? r.Record.EditorID, StringComparer.OrdinalIgnoreCase)
                .Select(r => new EcoAmmoConversion(this, r))];

    /// <summary>The conversion's property naming the ammunition; null for a mod without one.</summary>
    public static ObjectModProperty? Ammo(IRecordContext conversion) => Property(conversion, "Ammo");

    public static ObjectModProperty? Property(IRecordContext conversion, string name) =>
        conversion.ObjectModProperties?.FirstOrDefault(p => p is { Type: ObjectModValueType.FormInt, Function: ObjectModFunction.Set } && p.Name == name);

    /// <summary>The leveled list NPCs carrying a weapon firing the ammunition take it from; null when no weapon in the load order gives one.</summary>
    public FormKey? NpcList(FormKey ammo) => _npcLists.Value.TryGetValue(ammo, out var list) ? list : null;

    /// <summary>The globals the conversion's recipe tests, each set to the value the recipe wants where it is not already.</summary>
    public IEnumerable<Edit> UnlockRecipe(FormKey conversion) =>
        _conditions.Value[conversion]
            .Where(c => c is { Function: "GetGlobalValue", Operator: "EqualTo", Parameter: not null, Value: not null })
            .Select(c => (Global: c.Parameter!.Value, Wanted: c.Value!.Value))
            .Where(c => GlobalTypes.Select(t => modlist.Record(c.Global, t)).OfType<IRecordContext>().FirstOrDefault()?.Field(RecordField.GlobalValue) is { } now && now != c.Wanted)
            .Select(c => new Edit(c.Global, new SetField(RecordField.GlobalValue, c.Wanted)));
}
