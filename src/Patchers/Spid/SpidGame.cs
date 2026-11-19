// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Spid;

/// <summary>Where Skyrim's SPID and SPID-F4 differ; the grammar, lookups, filters and order of distribution are otherwise one engine.</summary>
internal abstract class SpidGame
{
    /// <summary>The build for a game.</summary>
    public static SpidGame For(GameCategory game) => game == GameCategory.Fallout4 ? Fallout4Spid.Instance : SkyrimSpid.Instance;

    /// <summary>When it distributes, and its DLL.</summary>
    public abstract RuntimeStage Stage { get; }

    /// <summary>The player's base, which it never distributes to.</summary>
    public abstract FormKey Player { get; }

    /// <summary>A key without the modifier the build allows before its type; a key the build does not modify as written.</summary>
    public abstract string Unmodified(string key);

    /// <summary>Whether the teammate and dead traits are read.</summary>
    public abstract bool ActorStateTraits { get; }

    /// <summary>Whether a trailing <c>!</c> makes a chance deterministic, rather than failing to parse.</summary>
    public abstract bool DeterministicChance { get; }

    /// <summary>A level piece holding <c>(</c>, read as the build reads it.</summary>
    /// <returns>Null for a piece that fails the line, true for a range the game works out, false for one the build ignores.</returns>
    public abstract bool? ValueFilter(string piece);

    /// <summary>Why a line with <see cref="ValueFilter"/> ranges is not simulated.</summary>
    public abstract string ValueFiltersProblem { get; }

    /// <summary>The types a Form line infers as an item, by Mutagen's names.</summary>
    public abstract IReadOnlyList<string> Items { get; }

    /// <summary>The types a form filter may name that the build never matches an NPC by, by Mutagen's names.</summary>
    public abstract IReadOnlyList<string> Unmatched { get; }

    /// <summary>The types in the order the build distributes them.</summary>
    public abstract IReadOnlyList<SpidType> Order { get; }

    /// <summary>Whether an outfit goes only to an NPC with a default outfit.</summary>
    public abstract bool OutfitNeedsDefault { get; }

    /// <summary>Whether NPCs' editor IDs exist in game for string filters.</summary>
    public abstract bool NpcEditorIds(IModlistContext modlist);

    /// <summary>A type's place in <see cref="Order"/>.</summary>
    public int Rank(SpidType type) => Order.TakeWhile(t => t != type).Count();
}
