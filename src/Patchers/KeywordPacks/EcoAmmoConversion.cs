// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>
/// Makes an ammunition the one an ECO premade conversion converts a weapon to: fills the conversion's Ammo and NPCAmmoList properties and
/// sets the globals its recipe waits on, as ECO's ammo framework expects of an ammo mod.
/// </summary>
/// <param name="framework">ECO's conversions, recipes and the load order's NPC ammo lists.</param>
/// <param name="conversion">The premade conversion as the load order leaves it.</param>
internal sealed class EcoAmmoConversion(EcoAmmoFramework framework, IRecordContext conversion) : ITrait
{
    public TraitInfo Info { get; } = new(
        $"ECO_AmmoConversion_{conversion.Record.EditorID}",
        conversion.Name ?? conversion.Record.EditorID!,
        Strings.FormatEcoConversionDescription(conversion.Record.EditorID),
        Strings.EcoConversionCategory,
        ExclusiveGroup: "ECO_AmmoConversion",
        Group: "ECO",
        GroupName: EcoAmmoFramework.Name);

    public IReadOnlySet<string>? RecordTypes { get; } = new HashSet<string>(["Ammunition"], StringComparer.Ordinal);

    // an empty conversion, or this ammunition's
    public bool AppliesTo(IRecordContext record) =>
        record.RecordType == "Ammunition" && (EcoAmmoFramework.Ammo(conversion)?.Form is not { } ammo || ammo == record.FormKey);

    public bool IsPresent(IRecordContext record) => EcoAmmoFramework.Ammo(conversion)?.Form == record.FormKey;

    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (EcoAmmoFramework.Ammo(conversion) is not { } ammo)
        {
            yield break;
        }
        foreach (var edit in Fill(ammo, record.FormKey))
        {
            yield return edit;
        }
        if (EcoAmmoFramework.Property(conversion, "NPCAmmoList") is { } list && framework.NpcList(record.FormKey) is { } npcList)
        {
            foreach (var edit in Fill(list, npcList))
            {
                yield return edit;
            }
        }
        foreach (var edit in framework.UnlockRecipe(conversion.FormKey))
        {
            yield return edit;
        }
    }

    // whatever the project or another ammunition filled it with before
    private IEnumerable<Edit> Fill(ObjectModProperty property, Mutagen.Bethesda.Plugins.FormKey form) => property.Form == form
        ? []
        : [new Edit(conversion.FormKey, new DropObjectModProperties(property.Name)), new Edit(conversion.FormKey, new AddObjectModProperty(property with { Form = form }))];
}
