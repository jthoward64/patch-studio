// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>SkyUI's inventory entry object for an item: the members its data setter fills, and what decided each.</summary>
/// <remarks>Members hold what the Scaleform object holds: a double, a string, a bool, or null; an absent member is undefined.</remarks>
internal sealed class InventoryEntry
{
    public const double ArmorForm = 26;
    public const double WeaponForm = 41;

    /// <summary>The record types an entry is read from.</summary>
    public static readonly IReadOnlySet<string> RecordTypes = new HashSet<string> { "Armor", "Weapon" };

    private InventoryEntry(FormKey formKey, IReadOnlySet<string> keywords)
    {
        FormKey = formKey;
        Keywords = keywords;
    }

    public FormKey FormKey { get; }

    /// <summary>Keyword editor IDs, as the entry's <c>keywords</c> object names them.</summary>
    public IReadOnlySet<string> Keywords { get; }

    public Dictionary<string, object?> Members { get; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, string> Sources { get; } = [with(StringComparer.Ordinal)];

    public bool IsArmor => Members.GetValueOrDefault("formType") is ArmorForm;

    /// <summary>The entry SkyUI builds for an armor or weapon; null for other records.</summary>
    /// <param name="record">The record as the plugins leave it.</param>
    /// <param name="effective">Its keywords once runtime frameworks and the project's Edits apply.</param>
    /// <param name="modlist">Names the keywords.</param>
    public static InventoryEntry? Of(IRecordContext record, EffectiveRecord effective, IModlistContext modlist)
    {
        var keywords = EffectiveKeywords.EditorIds(effective, modlist, StringComparer.Ordinal);
        var entry = new InventoryEntry(record.FormKey, keywords);
        switch (record.Record)
        {
            case IArmorGetter armor:
                ArmorEntry.Fill(entry, armor, record.FormKey.ID, BipedSlotFlags.Of(effective.BipedSlots ?? record.BipedSlots ?? new HashSet<int>()));
                break;
            case IWeaponGetter weapon:
                WeaponEntry.Fill(entry, weapon, record.FormKey.ID);
                break;
            default:
                return null;
        }
        InventoryIcons.Fill(entry);
        return entry;
    }

    public void Set(string member, object? value, string source)
    {
        Members[member] = value;
        Sources[member] = source;
    }

    /// <summary>The columns SkyUI shows: weight class, slot and material for armor, type and material for weapons.</summary>
    /// <param name="members">Only rows for these members; all when null.</param>
    public IReadOnlyList<PreviewRow> Rows(IReadOnlySet<string>? members = null)
    {
        (string Label, string Member)[] columns = IsArmor
            ? [("Weight class", "weightClassDisplay"), ("Slot", "subTypeDisplay"), ("Material", "materialDisplay")]
            : [("Type", "subTypeDisplay"), ("Material", "materialDisplay")];
        return [.. columns.Where(c => members?.Contains(c.Member) ?? true).Select(c => new PreviewRow(c.Label, Text(c.Member), Sources.GetValueOrDefault(c.Member)))];
    }

    /// <summary>The icon the list draws, loaded as InventoryInjector's list entry hook loads it: under <c>Interface</c>, SkyUI's item icons when no source is set.</summary>
    public PreviewRow IconRow()
    {
        var swf = Members.GetValueOrDefault("iconSource") as string;
        var label = Members.GetValueOrDefault("iconLabel") as string ?? "default_misc";
        // SkyUI's changeIconColor draws an icon white when it has no colour
        var color = Members.GetValueOrDefault("iconColor") is double rgb ? (int)rgb : 0xFFFFFF;
        return new PreviewRow("Icon", label, $"{swf ?? "SkyUI's item icons"}, {Sources.GetValueOrDefault("iconLabel", "no label set")}")
        {
            Icon = new PreviewIcon("Interface/" + (swf ?? "skyui/icons_item_psychosteve.swf"), label, color),
        };
    }

    public string Text(string member) => Members.GetValueOrDefault(member) switch
    {
        string text => text,
        double number => number.ToString(CultureInfo.InvariantCulture),
        bool flag => flag ? "true" : "false",
        _ => "",
    };
}
