// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Helmet Toggle 2's keywords: the kind of headgear an armor is, headgear it leaves alone, and where headgear goes on or off.</summary>
internal static class HelmetToggle
{
    private const string Name = "Helmet Toggle";

    private const string Group = "HT";

    private static readonly IReadOnlySet<string> Plugin = Plugins.Of("Helmet Toggle 2.esp");

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Name, "HT_Armor", ItemTypes.Armor, Plugins: Plugin, Group: Group, GroupName: Name),
        new(Name, "HT_", ItemTypes.Armor, Only: new HashSet<string> { "HT_IgnoreHeadgear", "HT_DontManageThisItem" }, Plugins: Plugin, Group: Group, GroupName: Name, Notes: new Dictionary<string, KeywordNote>
        {
            ["HT_DontManageThisItem"] = new(Strings.NoteHtDontManage, Strings.NoteHtDontManageDescription),
        }),
        new(Name, "HT_", new HashSet<string> { "Npc" }, Only: new HashSet<string> { "HT_ApplyWorkaround" }, Plugins: Plugin, Group: Group, GroupName: Name, Notes: new Dictionary<string, KeywordNote>
        {
            ["HT_ApplyWorkaround"] = new(Strings.NoteHtWorkaround, Strings.NoteHtWorkaroundDescription),
        }),
        new(Name, "HT_", ItemTypes.Location, Only: new HashSet<string> { "HT_EquipHeadgearHere", "HT_UnequipHeadgearHere" }, Plugins: Plugin, Group: Group, GroupName: Name),
    ];
}
