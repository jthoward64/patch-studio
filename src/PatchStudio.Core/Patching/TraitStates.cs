// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Trait">The Trait.</param>
/// <param name="Records">The selected records it applies to.</param>
/// <param name="AppliedOn">Those that have it applied.</param>
/// <param name="PresentOn">Those that have what it gives once the project's Edits apply, applied or not.</param>
/// <param name="OriginalOn">Those that have what it gives as the load order leaves them, before any Edit.</param>
/// <param name="UsedOn">The Trait's <see cref="Contract.ITrait.UsedOn"/>.</param>
/// <param name="RecordTypes">The types of <paramref name="Records"/>.</param>
/// <param name="GivenBy">The runtime rules that give it where it is present, not applied and not from the load order.</param>
public sealed record TraitState(
    SessionTrait Trait,
    IReadOnlyList<FormKey> Records,
    IReadOnlySet<FormKey> AppliedOn,
    IReadOnlySet<FormKey> PresentOn,
    IReadOnlySet<FormKey> OriginalOn,
    IReadOnlySet<string>? UsedOn = null,
    IReadOnlySet<string>? RecordTypes = null,
    IReadOnlyList<RuntimeOrigin>? GivenBy = null)
{
    /// <summary>How the record types the load order uses it on match the records' types.</summary>
    public TraitFit Fit =>
        UsedOn is null ? TraitFit.Usual
        : UsedOn.Count == 0 ? TraitFit.Unused
        : UsedOn.All(t => RecordTypes?.Contains(t) ?? false) ? TraitFit.Usual
        : UsedOn.Any(t => RecordTypes?.Contains(t) ?? false) ? TraitFit.Mixed
        : TraitFit.Unusual;

    /// <summary>How many of the records have it applied.</summary>
    public int Applied => AppliedOn.Count;

    /// <summary>How many of the records have what it gives.</summary>
    public int Present => PresentOn.Count;

    public bool AppliedToAll => Applied == Records.Count;

    public bool PresentOnAll => Present == Records.Count;

    public bool PresentOnNone => Present == 0;

    /// <summary>Whether a record's plugin gave it and the project's Edits have taken it away there.</summary>
    public bool Replaced => OriginalOn.Any(r => !PresentOn.Contains(r));

    /// <summary>What toggling the Trait records: remove it where the project applied it when every record has it, else apply it.</summary>
    /// <returns>Null when every record has it from the load order alone, which the project cannot take away.</returns>
    public ProjectAction? Toggle() =>
        !PresentOnAll ? new ApplyTrait(Trait.QualifiedName, Records)
        : Applied > 0 ? new RemoveTrait(Trait.QualifiedName, Records)
        : null;
}

public static class TraitStates
{
    /// <summary>The Traits that apply to any of the records, with how many have each; a Trait that throws is left out.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits and applied Traits.</param>
    /// <param name="records">The selected records, as the load order leaves them.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<TraitState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        CancellationToken cancel = default)
    {
        var effective = Effective(replay, records, modlist, baseline, cancel);
        var original = records.ToDictionary(r => r.FormKey);
        var states = new List<TraitState>();
        foreach (var trait in sessions.Traits)
        {
            cancel.ThrowIfCancellationRequested();
            var applicable = effective.Where(r => Untrusted.Try(() => trait.Trait.AppliesTo(r) ? r : null) is not null).ToList();
            if (applicable.Count > 0)
            {
                bool Applied(IRecordContext r) => replay.Traits.TryGetValue(r.FormKey, out var on) && on.ContainsKey(trait.QualifiedName);
                var present = applicable.Where(r => Applied(r) || Untrusted.Try(() => trait.Trait.IsPresent(r) ? r : null) is not null).Select(r => r.FormKey).ToHashSet();
                var applied = applicable.Where(Applied).Select(r => r.FormKey).ToHashSet();
                var given = applicable.Select(r => original[r.FormKey]).Where(r => Untrusted.Try(() => trait.Trait.IsPresent(r) ? r : null) is not null).Select(r => r.FormKey).ToHashSet();
                var usedOn = Untrusted.Try(() => trait.Trait.UsedOn);
                // a runtime rule gives it where its own Edits are among the frameworks'
                var givenBy = present.Where(r => !applied.Contains(r) && !given.Contains(r)).Select(r => original[r])
                    .SelectMany(r => Untrusted.Try(() => trait.Trait.Expand(r).ToHashSet()) is { } edits
                        ? baseline(r).Where(b => edits.Contains(b.Edit)).Select(b => b.Origin).OfType<RuntimeOrigin>()
                        : [])
                    .Distinct().ToList();
                states.Add(new TraitState(
                    trait, [.. applicable.Select(r => r.FormKey)], applied, present, given, usedOn, applicable.Select(r => r.RecordType).ToHashSet(), givenBy));
            }
        }
        return states;
    }

    /// <summary>The records as runtime frameworks and then the project's Edits leave them.</summary>
    public static IReadOnlyList<IRecordContext> Effective(
        ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        CancellationToken cancel = default)
    {
        var edits = replay.Edits.ToLookup(e => e.Edit.Target, e => e.Edit);
        // runtime layers evaluate each record on its own, so large selections spread across cores
        return [.. records.AsParallel().AsOrdered().WithCancellation(cancel).Select(r => (IRecordContext)new EffectiveContext(r, EffectiveRecord.Of(r, baseline(r).Select(e => e.Edit).Concat(edits[r.FormKey])), modlist))];
    }
}
