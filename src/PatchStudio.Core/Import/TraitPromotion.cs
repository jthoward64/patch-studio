// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Import;

/// <summary>Puts Traits in place of an imported rule's keywords where a Trait adds that keyword alone on every record the rule matches.</summary>
/// <remarks>Two Traits of one exclusive group are left as keywords, as applying one takes the other off where adding keywords does not.</remarks>
internal sealed class TraitPromotion(PatcherSessions sessions)
{
    // each record type's Traits by the one keyword they add, from one record of the type
    private readonly Dictionary<string, ILookup<KeywordRef, SessionTrait>> _byType = [with(StringComparer.Ordinal)];

    /// <param name="rule">An imported rule.</param>
    /// <param name="matched">The records it matches.</param>
    public Rule Promote(Rule rule, IReadOnlyList<IRecordContext> matched)
    {
        if (matched.Count == 0 || !rule.Changes.Any(c => c is AddKeyword))
        {
            return rule;
        }
        var candidates = Candidates(matched[0]);
        var found = new Dictionary<KeywordRef, SessionTrait>();
        foreach (var add in rule.Changes.OfType<AddKeyword>())
        {
            if (candidates[add.Keyword].FirstOrDefault(t => matched.All(r => AddsAlone(t, r, add.Keyword))) is { } trait)
            {
                found[add.Keyword] = trait;
            }
        }
        var clashing = found.Values.Where(t => t.Trait.Info.ExclusiveGroup is not null).GroupBy(t => t.Trait.Info.ExclusiveGroup).Where(g => g.Count() > 1)
            .SelectMany(g => g).ToHashSet();
        return found.Values.Any(t => !clashing.Contains(t))
            ? rule with
            {
                Changes =
                [
                    .. rule.Changes.Select(c => c is AddKeyword add && found.TryGetValue(add.Keyword, out var trait) && !clashing.Contains(trait)
                        ? new HasTrait(trait.QualifiedName)
                        : c),
                ],
            }
            : rule;
    }

    private ILookup<KeywordRef, SessionTrait> Candidates(IRecordContext sample)
    {
        if (!_byType.TryGetValue(sample.RecordType, out var byKeyword))
        {
            _byType[sample.RecordType] = byKeyword = sessions.Traits
                .Select(t => (Trait: t, Edits: Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, sample) ? Untrusted.Try(() => t.Trait.Expand(sample).ToList()) : null))
                .Where(t => t.Edits is [{ Change: AddKeyword }])
                .ToLookup(t => ((AddKeyword)t.Edits![0].Change).Keyword, t => t.Trait);
        }
        return byKeyword;
    }

    private static bool AddsAlone(SessionTrait trait, IRecordContext record, KeywordRef keyword) =>
        Untrusted.Try(() => trait.Trait.Expand(record).ToList()) is [var edit] && edit == new Edit(record.FormKey, new AddKeyword(keyword));
}
