// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Spid;

/// <summary>What an entry distributes, in the order SPID distributes the types (Distribute.cpp:10-132); <see cref="Form"/> is inferred.</summary>
internal enum SpidType
{
    Keyword,
    Faction,
    Perk,
    Spell,
    LevSpell,
    Shout,
    Package,
    Item,
    Skin,
    SleepOutfit,
    Outfit,
    Form,
}

/// <summary>String filters (LookupConfigs.h:369-397): every ALL, no NOT, one MATCH, and one ANY substring.</summary>
internal sealed record SpidStrings(IReadOnlyList<string> All, IReadOnlyList<string> Not, IReadOnlyList<string> Match, IReadOnlyList<string> Any)
{
    public static SpidStrings None { get; } = new([], [], [], []);
}

/// <summary>Form filters (LookupConfigs.h:401-433): every ALL, no NOT, one MATCH.</summary>
internal sealed record SpidForms(IReadOnlyList<SpidReference> All, IReadOnlyList<SpidReference> Not, IReadOnlyList<SpidReference> Match)
{
    public static SpidForms None { get; } = new([], [], []);
}

/// <summary>Level filters (LookupConfigs.h:436-485).</summary>
/// <param name="Min">The least actor level.</param>
/// <param name="Max">The greatest actor level.</param>
/// <param name="Skills">Whether skill or skill weight ranges are given, which come from class and level at runtime.</param>
internal sealed record SpidLevels(int Min, int Max, bool Skills)
{
    public static SpidLevels None { get; } = new(0, ushort.MaxValue, false);
}

/// <summary>Trait filters (LookupConfigs.h:488-541): each null when not asked for.</summary>
internal sealed record SpidTraits(bool? Female, bool? Unique, bool? Summonable, bool? Child, bool? Leveled, bool? Teammate, bool? Dead)
{
    public static SpidTraits None { get; } = new(null, null, null, null, null, null, null);
}

/// <summary>A regular distribution line, parsed (LookupConfigs.h:338-591).</summary>
/// <param name="Source">The line.</param>
/// <param name="Key">The key as written.</param>
/// <param name="Type">The type the key names.</param>
/// <param name="Form">What it distributes.</param>
/// <param name="Value">The value as sanitized.</param>
/// <param name="Strings">Its string filters.</param>
/// <param name="Forms">Its form filters.</param>
/// <param name="Levels">Its level filters.</param>
/// <param name="Traits">Its trait filters.</param>
/// <param name="Count">The count or count range, or a package's index as both.</param>
/// <param name="Chance">The chance from 0 to 1; 1 always passes.</param>
internal sealed record SpidEntry(
    RuleSource Source, string Key, SpidType Type, SpidReference Form, string Value, SpidStrings Strings, SpidForms Forms, SpidLevels Levels, SpidTraits Traits,
    (int Min, int Max) Count, double Chance);

/// <summary>A Linked, Death or ExclusiveGroup line, kept as written.</summary>
internal sealed record SpidCarried(RuleSource Source, string Key, string Value);
