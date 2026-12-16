// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>
/// What Dynamic Feminine Female Modesty Animations counts a piece worn alone as covering, by its animations' OAR conditions, read simply where
/// they contradict each other, as with Modesty and NoModestyBottom on a bottom.
/// </summary>
internal static class ModestyCoverage
{
    public const string Revealing = "Modesty";
    public const string Covering = "NoModesty";
    public const string Top = "NoModestyTop";
    public const string Bottom = "NoModestyBottom";
    public const string All = "NoModestyAll";

    /// <summary>Its keywords, its own for slots before those for any slot.</summary>
    public static IReadOnlyList<string> Keywords { get; } = [Revealing, Covering, Top, Bottom, All];

    /// <summary>The vanilla body keywords it reads, ArmorCuirass and ClothingBody.</summary>
    public static IReadOnlyList<FormKey> Body { get; } = [FormKey.Factory("06C0EC:Skyrim.esm"), FormKey.Factory("0A8657:Skyrim.esm")];

    private static readonly int[] Chest = [46, 48, 56, 59];
    private static readonly int[] Bottoms = [49, 52];
    private static readonly int[] Low = [44, 45, 53, 54];

    /// <returns>Whether the piece counts as covering the top, and the bottom.</returns>
    /// <param name="slots">Its biped slots, by number from 30.</param>
    /// <param name="body">Whether it has a vanilla body keyword, ArmorCuirass or ClothingBody.</param>
    /// <param name="keywords">Its DFFMA keywords, by editor ID.</param>
    public static (bool Top, bool Bottom) Of(IReadOnlySet<int> slots, bool body, IReadOnlySet<string> keywords)
    {
        var (revealing, covering, all) = (keywords.Contains(Revealing), keywords.Contains(Covering), keywords.Contains(All));
        var top = all || keywords.Contains(Top) || (slots.Contains(32) && !revealing && (covering || body)) || (covering && Chest.Any(slots.Contains));
        var bottom = all || keywords.Contains(Bottom)
            || (slots.Contains(32) && covering)
            || (Bottoms.Any(slots.Contains) && (covering || (body && !revealing)))
            || (covering && Low.Any(slots.Contains));
        return (top, bottom);
    }

    /// <returns>
    /// The fewest of the keywords offered that, with those the piece holds, make it count as covering what is wanted, its own for slots
    /// first; empty when what it holds already does; null when no addition does.
    /// </returns>
    /// <param name="slots">Its biped slots, by number from 30.</param>
    /// <param name="body">Whether it has a vanilla body keyword.</param>
    /// <param name="wanted">Whether it should count as covering the top, and the bottom.</param>
    /// <param name="offered">The keywords that can be given, by editor ID.</param>
    /// <param name="held">Its DFFMA keywords, by editor ID.</param>
    public static IReadOnlySet<string>? For(IReadOnlySet<int> slots, bool body, (bool Top, bool Bottom) wanted, IReadOnlyList<string> offered, IReadOnlySet<string> held)
    {
        List<string> free = [.. offered.Where(k => !held.Contains(k))];
        return Enumerable.Range(0, 1 << free.Count)
            .Select(mask => free.Where((_, i) => (mask & (1 << i)) != 0).ToHashSet(StringComparer.Ordinal))
            .OrderBy(set => set.Count)
            .ThenBy(set => set.Count(k => k is Top or Bottom or All))
            .FirstOrDefault(set => Of(slots, body, set.Union(held).ToHashSet(StringComparer.Ordinal)) == wanted);
    }
}
