// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>One branch of an if-else chain of the script: the item having any of the keywords or texts gives the global.</summary>
/// <param name="Global">The global it gives, unless a condition shows it already.</param>
/// <param name="Keywords">Keywords, any of which the item carries.</param>
/// <param name="InEditorId">Texts, any of which its editor ID holds.</param>
/// <param name="InName">Texts, any of which its name holds.</param>
internal sealed record CcorBranch(string Global, string[] Keywords, string[] InEditorId, string[] InName)
{
    /// <summary>A learning global the branch also gives; null for none.</summary>
    public string? Learning { get; init; }

    /// <summary>A test in place of the lists; null to use them.</summary>
    public Func<CcorItem, CcorPass, bool>? Test { get; init; }

    /// <summary>What the branch adds before its global; null for nothing.</summary>
    public Action<CcorPass>? Before { get; init; }

    public bool Holds(CcorItem item, CcorPass pass) =>
        Test?.Invoke(item, pass) ?? (Keywords.Any(item.K) || InEditorId.Any(item.E) || InName.Any(item.F));

    /// <summary>The first branch the item takes gives its global; with none, the last global, unless the item is a menu option.</summary>
    public static void Run(IReadOnlyList<CcorBranch> chain, string otherwise, CcorItem item, CcorPass pass)
    {
        if (chain.FirstOrDefault(b => b.Holds(item, pass)) is { } taken)
        {
            taken.Before?.Invoke(pass);
            if (pass.NotHas(taken.Global))
            {
                pass.Global(taken.Global);
            }
            if (taken.Learning is { } learning && pass.NotHas(learning))
            {
                pass.Learning(learning);
            }
        }
        else if (pass.NotHas(otherwise) && !item.E("MenuOption"))
        {
            pass.Global(otherwise);
        }
    }

    public static CcorBranch B(string global, string[]? keywords = null, string[]? inEditorId = null, string[]? inName = null) =>
        new(global, keywords ?? [], inEditorId ?? [], inName ?? []);
}
