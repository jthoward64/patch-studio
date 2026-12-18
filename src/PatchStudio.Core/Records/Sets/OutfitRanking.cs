// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records.Sets;

/// <summary>
/// The outfits a seed's set allows, ranked by how much of the set they hold and how well each piece's colour and variant words match the seed's;
/// roles the set lacks are filled from the mod's other pieces, ranked below.
/// </summary>
internal sealed class OutfitRanking
{
    // combinations tried in full; past this, each role changed alone from the best
    private const int Most = 5000;
    // a role's best matching alternatives combined
    private const int Ranked = 4;
    // the best outfits whose gaps are filled, and the pieces tried for each gap
    private const int Filled = 20;
    private const int Fillers = 2;
    private const double MatchWeight = 0.8;
    private const double MixedCost = 0.6;

    private static readonly FrozenSet<string> Colours =
        "RED BLUE BLACK WHITE GREEN BROWN GREY GRAY YELLOW ORANGE PURPLE PINK GOLD GOLDEN SILVER DARK LIGHT TAN BEIGE NAVY CRIMSON".Split(' ').ToFrozenSet(StringComparer.Ordinal);

    private readonly ModArmors _mods;
    private readonly FormKey _seed;
    private readonly List<List<List<FormKey>>> _roles;
    private readonly HashSet<FormKey> _members;
    private readonly HashSet<string> _common;
    private readonly Dictionary<FormKey, HashSet<string>> _variants = [];
    private readonly (uint Head, uint Torso, uint Arms, uint Shield) _slots;

    public OutfitRanking(ModArmors mods, FormKey seed)
    {
        _mods = mods;
        _seed = seed;
        var set = mods.Sets.First(s => s.Contains(seed));
        _roles = SetRoles.Of(set, Slots);
        _members = [.. _roles.SelectMany(r => r.SelectMany(a => a))];
        _common = _members.Select(Words).Aggregate((all, words) => [.. all.Intersect(words, StringComparer.Ordinal)]);
        var game = KnownGames.For(mods.Release);
        uint Mask(SlotGroupKind kind) => Flags(game.SlotGroups.Where(g => g.Kind == kind).SelectMany(g => g.Slots));
        _slots = (Mask(SlotGroupKind.Head), Mask(SlotGroupKind.Torso), Mask(SlotGroupKind.Arms), Flags([game.ShieldSlot]));
    }

    public IReadOnlyList<OutfitProposal> Proposals()
    {
        var own = _roles.First(r => r.Any(a => a.Contains(_seed)));
        var seedAlternative = own.First(a => a.Contains(_seed));
        // a shield is gear, worn in a quarter of the outfits whose set has one
        List<List<List<FormKey>>> others = [.. _roles.Where(r => r != own && !r.All(a => a.All(k => Slots(k) == _slots.Shield)))];
        List<List<List<FormKey>>> ranked = [.. others.Select(r => r.OrderByDescending(Match).ToList())];
        List<List<List<FormKey>?>> options = [.. ranked.Select(r => (List<List<FormKey>?>)[null, .. r.Take(r.Count > Ranked ? Ranked : r.Count)])];
        var gaps = Gaps();

        List<Candidate> found = [];
        foreach (var choice in options.Aggregate(1L, (n, o) => n * o.Count) <= Most ? Product(options) : Greedy(options))
        {
            List<List<FormKey>> chosen = [seedAlternative, .. choice.OfType<List<FormKey>>()];
            if (Fits(chosen))
            {
                found.Add(new(Score(chosen, others.Count + 1, mixed: false), chosen, choice, null));
            }
        }
        if (gaps.Count > 0)
        {
            foreach (var top in found.OrderByDescending(c => c.Score).Take(Filled).ToList())
            {
                List<List<FormKey>> chosen = [.. top.Alternatives];
                var picks = new FormKey?[gaps.Count];
                for (var g = 0; g < gaps.Count; g++)
                {
                    foreach (var piece in gaps[g].Take(Fillers))
                    {
                        if (Fits([.. chosen, [piece]]))
                        {
                            chosen.Add([piece]);
                            picks[g] = piece;
                            break;
                        }
                    }
                }
                if (chosen.Count > top.Alternatives.Count)
                {
                    found.Add(new(Score(chosen, others.Count + 1, mixed: true), chosen, top.Choice, picks));
                }
            }
        }
        var bodied = found.Where(c => c.Alternatives.Any(a => a.Any(k => (Slots(k) & _slots.Torso) != 0))).ToList();
        return
        [
            .. (bodied.Count > 0 ? bodied : found).OrderByDescending(c => c.Score)
                .Select(c => Proposal(c, own, seedAlternative, ranked, gaps))
                .DistinctBy(p => string.Join(' ', p.Pieces.Select(k => k.ToString()).Order(StringComparer.Ordinal))),
        ];
    }

    private sealed record Candidate(double Score, List<List<FormKey>> Alternatives, IReadOnlyList<List<FormKey>?> Choice, FormKey?[]? Picks);

    private OutfitProposal Proposal(Candidate c, List<List<FormKey>> own, List<FormKey> seedAlternative, List<List<List<FormKey>>> ranked, List<List<FormKey>> gaps)
    {
        List<ProposedRole> roles = [new([.. own], own.IndexOf(seedAlternative), Filled: false)];
        roles.AddRange(ranked.Select((r, i) => new ProposedRole([.. r], c.Choice[i] is { } chosen ? r.IndexOf(chosen) : null, Filled: false)));
        if (c.Picks is { } picks)
        {
            roles.AddRange(gaps.Select((g, i) => new ProposedRole([.. g.Select(k => (IReadOnlyList<FormKey>)[k])], picks[i] is { } k ? g.IndexOf(k) : null, Filled: true)));
        }
        HashSet<FormKey> pieces = [.. c.Alternatives.SelectMany(a => a)];
        List<LighterProposal> lighter = [];
        foreach (var (kind, mask) in new[] { (LighterOutfit.WithoutHead, _slots.Head), (LighterOutfit.WithoutHeadAndArms, _slots.Head | _slots.Arms) })
        {
            HashSet<FormKey> kept = [.. pieces.Where(k => k == _seed || Slots(k) == 0 || (Slots(k) & ~mask) != 0)];
            if (!kept.SetEquals(pieces) && !lighter.Any(l => l.Pieces.SetEquals(kept)))
            {
                lighter.Add(new(kind, kept));
            }
        }
        return new(_seed, roles, c.Picks is not null, lighter);
    }

    // each group of the mod's other pieces on slots the set leaves free, best matching first
    private List<List<FormKey>> Gaps()
    {
        var mod = _mods.ModOf(_seed);
        var used = _members.Aggregate(0u, (all, k) => all | Slots(k));
        List<FormKey> extra =
        [
            .. _mods.Pieces.Keys.Where(k => string.Equals(_mods.ModOf(k), mod, StringComparison.OrdinalIgnoreCase) && !_members.Contains(k) && Slots(k) != 0 && (Slots(k) & used) == 0)
                .OrderBy(k => k.ToString().ToUpperInvariant(), StringComparer.Ordinal),
        ];
        return
        [
            .. SetGrouping.Components(extra.Count, (a, b) => (Slots(extra[a]) & Slots(extra[b])) != 0)
                .Select(c => c.Select(i => extra[i]).OrderByDescending(k => Match([k])).ToList()),
        ];
    }

    private double Score(List<List<FormKey>> alternatives, int roles, bool mixed)
    {
        var complete = (double)alternatives.Count(a => a.All(_members.Contains)) / roles;
        var match = 0.0;
        for (var i = 1; i < alternatives.Count; i++)
        {
            match += Match(alternatives[i]);
        }
        match /= Math.Max(alternatives.Count - 1, 1);
        return complete + (MatchWeight * match) - (mixed ? MixedCost : 0);
    }

    // a clash of colours costs most; then the share of variant words in common
    private double Match(List<FormKey> alternative)
    {
        var seed = Variant(_seed);
        HashSet<string> other = [.. alternative.SelectMany(Variant)];
        var (seedColours, otherColours) = (seed.Where(Colours.Contains).ToHashSet(StringComparer.Ordinal), other.Where(Colours.Contains).ToHashSet(StringComparer.Ordinal));
        var colour = seedColours.Count > 0 && otherColours.Count > 0 && !seedColours.Overlaps(otherColours) ? 0.0 : 1.0;
        var union = seed.Union(other, StringComparer.Ordinal).Count();
        var words = union == 0 ? 1.0 : (double)seed.Intersect(other, StringComparer.Ordinal).Count() / union;
        return (0.6 * colour) + (0.4 * words);
    }

    // the words that tell a piece from the set's others
    private HashSet<string> Variant(FormKey piece)
    {
        if (!_variants.TryGetValue(piece, out var variant))
        {
            _variants[piece] = variant = [.. Words(piece).Except(_common, StringComparer.Ordinal)];
        }
        return variant;
    }

    private HashSet<string> Words(FormKey piece) => [.. SetWords.Words(_mods.Pieces[piece].Name), .. SetWords.Words(_mods.Pieces[piece].EditorId)];

    private bool Fits(List<List<FormKey>> alternatives)
    {
        var seen = 0u;
        foreach (var piece in alternatives.SelectMany(a => a))
        {
            if ((Slots(piece) & seen) != 0)
            {
                return false;
            }
            seen |= Slots(piece);
        }
        return true;
    }

    private uint Slots(FormKey piece) => _mods.Pieces[piece].Slots;

    private static uint Flags(IEnumerable<int> slots) => slots.Where(s => s is >= 30 and < 62).Aggregate(0u, (all, s) => all | (1u << (s - 30)));

    // every choice in the order itertools.product gives: the last option changing fastest
    private static IEnumerable<List<List<FormKey>?>> Product(List<List<List<FormKey>?>> options)
    {
        var at = new int[options.Count];
        while (true)
        {
            yield return [.. options.Select((o, i) => o[at[i]])];
            var i = options.Count - 1;
            while (i >= 0 && ++at[i] == options[i].Count)
            {
                at[i--] = 0;
            }
            if (i < 0)
            {
                yield break;
            }
        }
    }

    // the best of each option, then each option changed alone
    private static IEnumerable<List<List<FormKey>?>> Greedy(List<List<List<FormKey>?>> options)
    {
        List<List<FormKey>?> best = [.. options.Select(o => o.Count > 1 ? o[1] : null)];
        yield return best;
        for (var i = 0; i < options.Count; i++)
        {
            foreach (var option in options[i])
            {
                if (!ReferenceEquals(option, best[i]))
                {
                    yield return [.. best.Take(i), option, .. best.Skip(i + 1)];
                }
            }
        }
    }
}
