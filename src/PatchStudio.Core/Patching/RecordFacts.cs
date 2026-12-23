// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <param name="QualifiedName">The Trait's name, qualified by its patcher.</param>
/// <param name="Name">What the user sees.</param>
/// <param name="Group">Its group, such as SAKR.</param>
/// <param name="GroupName">The group's full name.</param>
public sealed record FactTrait(string QualifiedName, string Name, string Group, string GroupName);

/// <summary>What each record may carry besides, as the game rolls for it; records that may carry nothing more are left out.</summary>
/// <param name="Keywords">Keywords by editor ID.</param>
/// <param name="Traits">Traits by qualified name.</param>
/// <param name="Frameworks">Runtime frameworks that may change it.</param>
public sealed record PossibleFacts(
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Keywords, IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Traits, IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Frameworks);

/// <summary>What each record carries once runtime frameworks and then the project's Edits apply, for the record list to filter and count by.</summary>
/// <param name="Keywords">Each record's keywords by editor ID, those the load order lacks included.</param>
/// <param name="Traits">Each record's Traits, by qualified name, that apply to it and that it has applied or has what they give.</param>
/// <param name="Frameworks">The runtime frameworks that change each record.</param>
/// <param name="Applying">The Traits that apply to any of the records, in the order the patchers offer them.</param>
/// <param name="Possible">What a roll the game makes decides, left out of the rest; null when nothing is.</param>
public sealed record RecordFacts(
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Keywords,
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Traits,
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Frameworks,
    IReadOnlyList<FactTrait> Applying,
    PossibleFacts? Possible = null)
{
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits and applied Traits.</param>
    /// <param name="records">The records as the load order leaves them.</param>
    /// <param name="modlist">Names keywords.</param>
    /// <param name="runtime">What runtime frameworks do to a record.</param>
    /// <param name="effectiveOf">The record as runtime frameworks and then the project's Edits leave it.</param>
    /// <param name="rolling">The runtime frameworks that may change a record by a roll the game makes.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    /// <remarks>A Trait that throws counts as neither applying nor present.</remarks>
    public static RecordFacts Of(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IReadOnlyList<AppliedEdit>> runtime,
        Func<IRecordContext, IRecordContext> effectiveOf, Func<IRecordContext, IReadOnlyList<string>> rolling, CancellationToken cancel = default)
    {
        List<SessionTrait> traits = [.. sessions.Traits];
        // each type asks only the Traits that can apply to it
        var forType = new System.Collections.Concurrent.ConcurrentDictionary<string, int[]>(StringComparer.Ordinal);
        int[] Asked(string type) => forType.GetOrAdd(type, t => [.. Enumerable.Range(0, traits.Count).Where(i => traits[i].Trait.RecordTypes is not { } types || types.Contains(t))]);
        (IReadOnlySet<string> Keywords, IReadOnlySet<string> Traits, List<int> Applies) Read(IRecordContext record)
        {
            replay.Traits.TryGetValue(record.FormKey, out var applied);
            var applies = new List<int>();
            var present = new HashSet<string>(StringComparer.Ordinal);
            foreach (var i in Asked(record.RecordType))
            {
                var trait = traits[i];
                if (!Untrusted.Holds(static (t, r) => t.AppliesTo(r), trait.Trait, record))
                {
                    continue;
                }
                applies.Add(i);
                if ((applied?.ContainsKey(trait.QualifiedName) ?? false) || Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record))
                {
                    present.Add(trait.QualifiedName);
                }
            }
            var keywords = record.KeywordRefs.Select(k => k switch
            {
                KeywordForm form => modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword named => named.EditorId,
                _ => null,
            }).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            return (keywords, present, applies);
        }
        var found = records.AsParallel().AsOrdered().WithCancellation(cancel).Select(record =>
        {
            var (effective, effects) = (effectiveOf(record), runtime(record));
            var held = Read(effective);
            var frameworks = effects.Select(e => e.Origin).OfType<RuntimeOrigin>().Select(o => o.Framework).ToHashSet(StringComparer.Ordinal);
            if (effective.Possible is not { } possible)
            {
                return (record.FormKey, held.Keywords, held.Traits, Frameworks: (IReadOnlySet<string>)frameworks, held.Applies, May: ((IReadOnlySet<string> Keywords, IReadOnlySet<string> Traits, IReadOnlySet<string> Frameworks)?)null);
            }
            var may = Read(possible);
            return (record.FormKey, Both(held.Keywords, may.Keywords), Both(held.Traits, may.Traits), frameworks, [.. held.Applies.Union(may.Applies)],
                (Either(held.Keywords, may.Keywords), Either(held.Traits, may.Traits), rolling(record).Where(f => !frameworks.Contains(f)).ToHashSet(StringComparer.Ordinal)));
        }).ToList();
        var applying = found.SelectMany(f => f.Applies).ToHashSet();
        return new RecordFacts(
            found.ToDictionary(f => f.FormKey, f => f.Keywords),
            found.ToDictionary(f => f.FormKey, f => f.Traits),
            found.ToDictionary(f => f.FormKey, f => f.Frameworks),
            [.. Enumerable.Range(0, traits.Count).Where(applying.Contains).Select(i => traits[i])
                .Select(t => new FactTrait(t.QualifiedName, t.Trait.Info.DisplayName, t.Group, t.GroupName))],
            found.Exists(f => f.May is not null)
                ? new PossibleFacts(MayHold(f => f.Keywords), MayHold(f => f.Traits), MayHold(f => f.Frameworks))
                : null);

        Dictionary<FormKey, IReadOnlySet<string>> MayHold(Func<(IReadOnlySet<string> Keywords, IReadOnlySet<string> Traits, IReadOnlySet<string> Frameworks), IReadOnlySet<string>> of) =>
            found.Where(f => f.May is { } may && of(may).Count > 0).ToDictionary(f => f.FormKey, f => of(f.May!.Value));
    }

    // what it has whichever way the rolls come out
    private static HashSet<string> Both(IReadOnlySet<string> held, IReadOnlySet<string> may) => held.Where(may.Contains).ToHashSet(((HashSet<string>)held).Comparer);

    // what it has only when they come out one way
    private static HashSet<string> Either(IReadOnlySet<string> held, IReadOnlySet<string> may)
    {
        var either = held.ToHashSet(((HashSet<string>)held).Comparer);
        either.SymmetricExceptWith(may);
        return either;
    }
}
