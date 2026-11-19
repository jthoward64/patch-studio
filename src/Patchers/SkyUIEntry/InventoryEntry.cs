// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyUIEntry;

/// <summary>SkyUI's inventory entry object for an item: the members its data setter fills, and what decided each.</summary>
/// <remarks>Members hold what the Scaleform object holds: a double, a string, a bool, or null; an absent member is undefined.</remarks>
public sealed class InventoryEntry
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
    /// <param name="effective">The record once runtime frameworks and the project's Edits apply; its fields are the plugins'.</param>
    public static InventoryEntry? Of(EffectiveContext effective)
    {
        var entry = new InventoryEntry(effective.FormKey, effective.KeywordEditorIds.ToHashSet(StringComparer.Ordinal));
        switch (effective.Record)
        {
            case IArmorGetter armor:
                ArmorEntry.Fill(entry, armor, effective.FormKey.ID, BipedSlotFlags.Of(effective.BipedSlots ?? new HashSet<int>()));
                break;
            case IWeaponGetter weapon:
                WeaponEntry.Fill(entry, weapon, effective.FormKey.ID);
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
            ? [(Strings.ColumnWeightClass, "weightClassDisplay"), (Strings.ColumnSlot, "subTypeDisplay"), (Strings.ColumnMaterial, "materialDisplay")]
            : [(Strings.ColumnType, "subTypeDisplay"), (Strings.ColumnMaterial, "materialDisplay")];
        return [.. columns.Where(c => members?.Contains(c.Member) ?? true).Select(c => new PreviewRow(c.Label, Text(c.Member), Sources.GetValueOrDefault(c.Member)))];
    }

    /// <summary>The icon the list draws, loaded as InventoryInjector's list entry hook loads it: under <c>Interface</c>, SkyUI's item icons when no source is set.</summary>
    public PreviewRow IconRow()
    {
        var swf = Members.GetValueOrDefault("iconSource") as string;
        var label = Members.GetValueOrDefault("iconLabel") as string ?? "default_misc";
        // SkyUI's changeIconColor draws an icon white when it has no colour
        var color = Members.GetValueOrDefault("iconColor") is double rgb ? (int)rgb : 0xFFFFFF;
        return new PreviewRow(Strings.ColumnIcon, label, Strings.FormatIconSource(swf ?? Strings.ItemIcons, Sources.GetValueOrDefault("iconLabel", Strings.NoLabel)))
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
