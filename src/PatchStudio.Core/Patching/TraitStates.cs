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
/// <param name="AppliedBy">The installed rules that decided the Recipe suggestions applying it where it is applied, each once.</param>
/// <param name="Value">What the records hold of an <see cref="IValueTrait"/>; null when none do or they differ.</param>
/// <param name="Differs">Whether the records hold different values of it, or only some hold one.</param>
/// <param name="Carried">Whether a record without it applied has it by a keyword the project can take off, such as one its plugin gives.</param>
public sealed record TraitState(
    SessionTrait Trait,
    IReadOnlyList<FormKey> Records,
    IReadOnlySet<FormKey> AppliedOn,
    IReadOnlySet<FormKey> PresentOn,
    IReadOnlySet<FormKey> OriginalOn,
    IReadOnlySet<string>? UsedOn = null,
    IReadOnlySet<string>? RecordTypes = null,
    IReadOnlyList<RuntimeOrigin>? GivenBy = null,
    IReadOnlyList<AppliedRule>? AppliedBy = null,
    TraitValue? Value = null,
    bool Differs = false,
    bool Carried = false)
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

    public bool PresentOnAll => Present == Records.Count;

    public bool PresentOnNone => Present == 0;

    /// <summary>Whether the project can take it off any of the records.</summary>
    public bool CanRemove => Applied > 0 || Carried;

    /// <summary>Whether a record's plugin gave it and the project's Edits have taken it away there.</summary>
    public bool Replaced => OriginalOn.Any(r => !PresentOn.Contains(r));

    /// <summary>Whether the other state holds the same: the same Trait over the same records, each set and list alike.</summary>
    public bool SameAs(TraitState other) =>
        ReferenceEquals(this, other)
        || (other is not null && ReferenceEquals(Trait, other.Trait) && Records.SequenceEqual(other.Records) && AppliedOn.SetEquals(other.AppliedOn)
            && PresentOn.SetEquals(other.PresentOn) && OriginalOn.SetEquals(other.OriginalOn) && Alike(UsedOn, other.UsedOn) && Alike(RecordTypes, other.RecordTypes)
            && Value == other.Value && Differs == other.Differs && Carried == other.Carried && (GivenBy ?? []).SequenceEqual(other.GivenBy ?? []) && (AppliedBy ?? []).SequenceEqual(other.AppliedBy ?? []));

    private static bool Alike(IReadOnlySet<string>? first, IReadOnlySet<string>? second) =>
        first is null ? second is null : second is not null && first.SetEquals(second);

    /// <summary>What toggling the Trait records: remove it when every record has it, else apply it.</summary>
    /// <returns>Null when every record has it in a way the project cannot take away, such as from a runtime framework or by a link,
    /// or when it is an <see cref="IValueTrait"/> not applied, which takes a value.</returns>
    public ProjectAction? Toggle() =>
        Trait.Trait is not IValueTrait && !PresentOnAll ? new ApplyTrait(Trait.QualifiedName, Records)
        : CanRemove ? new RemoveTrait(Trait.QualifiedName, Records)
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
        CancellationToken cancel = default) =>
        For(sessions, replay, records, modlist, baseline, null, cancel);

    /// <summary>The Traits that apply to any of the records, with how many have each and the mods installing the rules that applied them; a Trait that throws is left out.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits and applied Traits.</param>
    /// <param name="records">The selected records, as the load order leaves them.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
    /// <param name="modOf">The mod installing a file; null to name none.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<TraitState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        Func<string, string?>? modOf, CancellationToken cancel = default) =>
        For(sessions, replay, records, Effective(replay, records, modlist, baseline, cancel), baseline, modOf, cancel);

    /// <summary>As the other overloads, with the records as runtime frameworks and then the project's Edits already leave them.</summary>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's Edits and applied Traits.</param>
    /// <param name="records">The selected records, as the load order leaves them.</param>
    /// <param name="effective">The same records, in the same order, as runtime frameworks and then the project's Edits leave them.</param>
    /// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
    /// <param name="modOf">The mod installing a file; null to name none.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public static IReadOnlyList<TraitState> For(
        PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> records, IReadOnlyList<IRecordContext> effective,
        Func<IRecordContext, IEnumerable<AppliedEdit>> baseline, Func<string, string?>? modOf, CancellationToken cancel = default)
    {
        var original = records.ToDictionary(r => r.FormKey);
        FormKey[] selected = [.. effective.Select(r => r.FormKey)];
        return [.. sessions.Traits.AsParallel().AsOrdered().WithCancellation(cancel).Select(State).OfType<TraitState>()];

        TraitState? State(SessionTrait trait)
        {
            bool Applied(IRecordContext r) => replay.Traits.TryGetValue(r.FormKey, out var on) && on.ContainsKey(trait.QualifiedName);
            // a gate says where a Trait may be added; a record having it already keeps it in view to be taken off
            var at = System.Buffers.ArrayPool<int>.Shared.Rent(effective.Count);
            try
            {
                var count = 0;
                for (var i = 0; i < effective.Count; i++)
                {
                    if (Untrusted.Holds(static (t, r) => t.AppliesTo(r) || t.IsPresent(r), trait.Trait, effective[i]) || Applied(effective[i]))
                    {
                        at[count++] = i;
                    }
                }
                if (count == 0)
                {
                    return null;
                }
                HashSet<FormKey> present = [], applied = [], given = [];
                var valued = trait.Trait as IValueTrait;
                var held = new Dictionary<FormKey, TraitValue?>();
                HashSet<string> types = [];
                var carried = false;
                foreach (var i in at.AsSpan(0, count))
                {
                    var record = effective[i];
                    var on = Applied(record);
                    if (on)
                    {
                        applied.Add(record.FormKey);
                    }
                    if (on || Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record))
                    {
                        present.Add(record.FormKey);
                        carried |= !carried && !on && valued is null && TraitKeywords.Removable(trait, record, baseline(records[i]));
                    }
                    if (Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, records[i]))
                    {
                        given.Add(record.FormKey);
                    }
                    if (valued is not null)
                    {
                        held[record.FormKey] = Untrusted.Try(() => valued.Held(record)) ?? replay.ValueOf(record.FormKey, trait.QualifiedName);
                    }
                    types.Add(record.RecordType);
                }
                var usedOn = Untrusted.Try(() => trait.Trait.UsedOn);
                // a runtime rule gives it where its own Edits are among the frameworks'
                var givenBy = present.Where(r => !applied.Contains(r) && !given.Contains(r)).Select(r => original[r])
                    .SelectMany(r => Untrusted.Try(() => trait.With(held.GetValueOrDefault(r.FormKey)).Trait.Expand(r).ToHashSet()) is { } edits
                        ? baseline(r).Where(b => edits.Contains(b.Edit)).Select(b => b.Origin).OfType<RuntimeOrigin>()
                        : [])
                    .Distinct().ToList();
                List<AppliedRule> appliedBy =
                [
                    .. applied.SelectMany(r => replay.EditsOn[r]).Select(e => e.Origin.Own()).Where(o => o?.Trait == trait.QualifiedName)
                        .Select(o => AppliedRule.Of(o!.Rule, trait.QualifiedName)).OfType<RuleReason>().Distinct().Select(b => new AppliedRule(b, modOf?.Invoke(b.Rule.Path))),
                ];
                // every Trait shares one list of the records
                IReadOnlyList<FormKey> list = count == selected.Length ? selected : new RecordSubset(selected, at.AsSpan(0, count).ToArray());
                var values = held.Values.Distinct().ToList();
                return new TraitState(trait, list, applied, present, given, usedOn, types, givenBy, appliedBy, values is [var same] ? same : null, values.Count > 1, carried);
            }
            finally
            {
                System.Buffers.ArrayPool<int>.Shared.Return(at);
            }
        }

    }

    /// <summary>The records as runtime frameworks and then the project's Edits leave them.</summary>
    public static IReadOnlyList<IRecordContext> Effective(
        ReplayResult replay, IReadOnlyList<IRecordContext> records, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline,
        CancellationToken cancel = default)
    {
        // runtime layers evaluate each record on its own, so large selections spread across cores
        return [.. records.AsParallel().AsOrdered().WithCancellation(cancel)
            .Select(r => (IRecordContext)EffectiveContext.Of(r, replay.EditsOn[r.FormKey].Concat(baseline(r)).Select(e => e.Edit), modlist))];
    }
}
