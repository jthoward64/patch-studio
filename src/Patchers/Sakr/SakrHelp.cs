// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Sakr;

/// <summary>What SAKR's keywords and groups mean, from its own description.</summary>
internal static class SakrHelp
{
    private const string Prefix = "sakr_kwd_";

    private const string MaleSuffix = "_MALE";

    private static readonly Dictionary<string, string> Notes = new(StringComparer.Ordinal)
    {
        ["armorTopFull"] = Strings.NoteArmorTopFull,
        ["armorTopBreast"] = Strings.NoteArmorTopBreast,
        ["armorTopLewd"] = Strings.NoteArmorTopLewd,
        ["armorBottomFull"] = Strings.NoteArmorBottomFull,
        ["armorBottomButt"] = Strings.NoteArmorBottomButt,
        ["armorBottomLewd"] = Strings.NoteArmorBottomLewd,
        ["pantyNormal"] = Strings.NotePantyNormal,
        ["pantyThong"] = Strings.NotePantyThong,
        ["pantyGString"] = Strings.NotePantyGString,
        ["braNormal"] = Strings.NoteBraNormal,
        ["braBikini"] = Strings.NoteBraBikini,
        ["braMicroBikini"] = Strings.NoteBraMicroBikini,
        ["pantsLong"] = Strings.NotePantsLong,
        ["pantsShorts"] = Strings.NotePantsShorts,
        ["pantsHotPants"] = Strings.NotePantsHotPants,
        ["pantsThong"] = Strings.NotePantsThong,
        ["skirtLong"] = Strings.NoteSkirtLong,
        ["skirtShort"] = Strings.NoteSkirtShort,
        ["skirtMini"] = Strings.NoteSkirtMini,
        ["skirtMicro"] = Strings.NoteSkirtMicro,
        ["topFull"] = Strings.NoteTopFull,
        ["topCleavage"] = Strings.NoteTopCleavage,
        ["topLowCutCleavage"] = Strings.NoteTopLowCutCleavage,
        ["topTagTankTop"] = Strings.NoteTopTagTankTop,
        ["topTagCropTop"] = Strings.NoteTopTagCropTop,
        ["topTagHalterTop"] = Strings.NoteTopTagHalterTop,
        ["topTagSideBoob"] = Strings.NoteTopTagSideBoob,
        ["stockingsLong"] = Strings.NoteStockingsLong,
        ["stockingsTagShiny"] = Strings.NoteStockingsTagShiny,
        ["shoesHighHeels"] = Strings.NoteShoesHighHeels,
        ["shoesKillerHeels"] = Strings.NoteShoesKillerHeels,
    };

    private static readonly Dictionary<string, string> Groups = new(StringComparer.Ordinal)
    {
        [Strings.GroupTopArmor] = Strings.HelpArmor,
        [Strings.GroupBottomArmor] = Strings.HelpArmor,
        [Strings.GroupBra] = Strings.HelpUnderwear,
        [Strings.GroupPanty] = Strings.HelpUnderwear,
        [Strings.GroupTop] = Strings.HelpOuterWear,
        [Strings.GroupPants] = Strings.HelpOuterWear,
        [Strings.GroupSkirt] = Strings.HelpSkirt,
        [Strings.GroupStockings] = Strings.HelpAccessory,
        [Strings.GroupShoes] = Strings.HelpAccessory,
    };

    /// <returns>Null for a keyword SAKR does not describe.</returns>
    public static string? NoteOf(string editorId)
    {
        var stem = editorId.StartsWith(Prefix, StringComparison.Ordinal) ? editorId[Prefix.Length..] : editorId;
        stem = stem.EndsWith(MaleSuffix, StringComparison.Ordinal) ? stem[..^MaleSuffix.Length] : stem;
        return Notes.GetValueOrDefault(stem)
            ?? (stem.EndsWith("TagSheer", StringComparison.Ordinal) ? Strings.NoteTagSheer
                : stem.EndsWith("TagTight", StringComparison.Ordinal) ? Strings.NoteTagTight
                : null);
    }

    /// <summary>Help by category and section, as <see cref="Kit.KeywordLayout.Build(IEnumerable{PatchStudio.Contract.TraitInfo}, IReadOnlySet{string}?, IReadOnlySet{string}?, Func{string, string?, string?}?)"/> takes it.</summary>
    public static string? Of(string? section) => section is null ? Strings.Help : Groups.GetValueOrDefault(section);
}
