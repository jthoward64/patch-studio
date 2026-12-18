// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Sets;

/// <summary>What a lighter outfit leaves off.</summary>
public enum LighterOutfit
{
    /// <summary>What sits only on the head.</summary>
    WithoutHead,

    /// <summary>What sits only on the head and arms.</summary>
    WithoutHeadAndArms,
}

/// <param name="Kind">What it leaves off.</param>
/// <param name="Pieces">Its pieces.</param>
public sealed record LighterProposal(LighterOutfit Kind, IReadOnlySet<FormKey> Pieces);

/// <param name="Alternatives">What can be worn in the role, best matching the armor proposed from first: one piece, or several worn together.</param>
/// <param name="Chosen">The alternative proposed, by its index; null for none.</param>
/// <param name="Filled">Whether the role is filled from the mod's other pieces, the set having none for it.</param>
public sealed record ProposedRole(IReadOnlyList<IReadOnlyList<FormKey>> Alternatives, int? Chosen, bool Filled);

/// <param name="Seed">The armor proposed from.</param>
/// <param name="Roles">The seed's role first, then its set's others, then those filled from the mod's other pieces.</param>
/// <param name="Mixed">Whether a role is filled from the mod's other pieces.</param>
/// <param name="Lighter">The same less what sits only on the head, then less the head and arms; one no lighter, or as light as an earlier one, left out.</param>
public sealed record OutfitProposal(FormKey Seed, IReadOnlyList<ProposedRole> Roles, bool Mixed, IReadOnlyList<LighterProposal> Lighter)
{
    /// <summary>The pieces chosen in every role.</summary>
    public IReadOnlySet<FormKey> Pieces { get; } = Roles.Where(r => r.Chosen is not null).SelectMany(r => r.Alternatives[r.Chosen!.Value]).ToHashSet();
}

/// <summary>Whole outfits built from the set of an armor: one alternative a role, no slot taken twice, the body covered, best first.</summary>
public static class OutfitProposals
{
    /// <param name="records">The modlist's records.</param>
    /// <param name="modOf">The mod installing a data file, such as a plugin; null where no mod manager gives one, the plugin then being a mod alone.</param>
    /// <param name="seeds">The armors to propose from; a copy, such as an enchanted armor, proposes from the armor it copies.</param>
    /// <returns>Each seed's proposals, best first, none alike; none for an armor no set holds, such as a creature's skin.</returns>
    public static IReadOnlyDictionary<FormKey, IReadOnlyList<OutfitProposal>> Of(RecordResolver records, Func<string, string?> modOf, IReadOnlyList<RecordSummary> seeds)
    {
        var mods = ModArmors.Of(records, modOf, seeds);
        return seeds.DistinctBy(s => s.FormKey).ToDictionary(
            s => s.FormKey,
            s => mods.Templates.GetValueOrDefault(s.FormKey, s.FormKey) is var own && mods.Pieces.ContainsKey(own) ? new OutfitRanking(mods, own).Proposals() : []);
    }
}
