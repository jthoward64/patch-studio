// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tng;

/// <summary>Whether an armor covers its wearer's genitals, as a keyword of TNG's plugin marks it (Util.cpp:41-48).</summary>
/// <param name="KeywordId">The keyword's ID in TNG's plugin.</param>
/// <param name="EditorId">The keyword's editor ID.</param>
/// <param name="RecordKey">The <c>[Armor]</c> key listing armors with it.</param>
/// <param name="ModKey">The <c>[Armor]</c> key listing plugins whose armors have it; null when there is none.</param>
internal sealed record TngStatus(uint KeywordId, string EditorId, string RecordKey, string? ModKey)
{
    public static readonly TngStatus Covering = new(0xFFD, "TNG_Covering", "CoveringRecord", null);
    public static readonly TngStatus Revealing = new(0xFFF, "TNG_Revealing", "RevealingRecord", "RevealingMod");
    public static readonly TngStatus RevealingOnlyWomen = new(0xFFB, "TNG_RevealingOnlyWomen", "FemaleRevealingRecord", "FemaleRevealingMod");
    public static readonly TngStatus RevealingOnlyMen = new(0xFFC, "TNG_RevealingOnlyMen", "MaleRevealingRecord", "MaleRevealingMod");

    /// <summary>In the order of the settings' <c>[ArmorStatus]</c> numbers (Inis.h:59).</summary>
    public static IReadOnlyList<TngStatus> All { get; } = [Covering, Revealing, RevealingOnlyWomen, RevealingOnlyMen];

    /// <summary>What the user sees it called.</summary>
    public string Name => KeywordId switch
    {
        0xFFD => Strings.Covering,
        0xFFF => Strings.Revealing,
        0xFFB => Strings.RevealingOnlyWomen,
        _ => Strings.RevealingOnlyMen,
    };

    /// <summary>What it means for the wearer (Util.cpp:41-48).</summary>
    public string Description => KeywordId switch
    {
        0xFFD => Strings.CoveringDescription,
        0xFFF => Strings.RevealingDescription,
        0xFFB => Strings.RevealingOnlyWomenDescription,
        _ => Strings.RevealingOnlyMenDescription,
    };

    /// <summary>Its keyword.</summary>
    /// <param name="plugin">TNG's plugin.</param>
    public FormKey Keyword(ModKey plugin) => new(plugin, KeywordId);

    /// <summary>The status an added keyword gives; null for another keyword.</summary>
    /// <param name="plugin">TNG's plugin.</param>
    /// <param name="keyword">The keyword.</param>
    public static TngStatus? Of(ModKey plugin, KeywordRef keyword) =>
        keyword is KeywordForm { FormKey: var form } && form.ModKey == plugin ? All.FirstOrDefault(s => s.KeywordId == form.ID) : null;

    /// <summary>Whether TNG gives it from a line only to an armor taking the body slot (Inis.cpp:481).</summary>
    public bool NeedsBody => this != Covering;
}
