// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>The item a recipe makes, as the script tests it; none when the recipe makes nothing read.</summary>
internal sealed class CcorItem(IRecordContext? item)
{
    public bool Is(string recordType) => item?.RecordType == recordType;

    /// <summary>Whether it carries the keyword.</summary>
    public bool K(string editorId) => item?.HasKeyword(editorId) == true;

    /// <summary>Whether its editor ID holds the text, in any case.</summary>
    public bool E(string text) => item?.EditorId?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Whether its name holds the text, in any case.</summary>
    public bool F(string text) => item?.Name?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Its armor type as xEdit shows it: <c>Clothing</c>, <c>Light Armor</c> or <c>Heavy Armor</c>; null for none.</summary>
    public string? ArmorType => (item?.Record as IArmorGetter)?.BodyTemplate?.ArmorType switch
    {
        Mutagen.Bethesda.Skyrim.ArmorType.Clothing => "Clothing",
        Mutagen.Bethesda.Skyrim.ArmorType.LightArmor => "Light Armor",
        Mutagen.Bethesda.Skyrim.ArmorType.HeavyArmor => "Heavy Armor",
        _ => null,
    };
}
