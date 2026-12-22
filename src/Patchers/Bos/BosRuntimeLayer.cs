// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>The base swaps, transforms and flags Base Object Swapper gives placed references from the _SWAP.ini files installed.</summary>
/// <remarks>Conditions are decided on where the reference is placed in the editor. Rolls BOS seeds the same way every time are worked out; those it makes
/// anew, and leveled targets, are decided in game and not simulated.</remarks>
public sealed class BosRuntimeLayer : RuleRunLayer
{
    private readonly BosConfig _config;
    private readonly IModlistContext _modlist;
    private readonly BosVersion _version;
    private readonly Lazy<BosPlan> _plan;

    internal BosRuntimeLayer(BosConfig config, IModlistContext modlist, BosVersion version)
    {
        _config = config;
        _modlist = modlist;
        _version = version;
        _plan = new(() => BosPlan.Make(config, modlist, version));
        Info = BosFramework.Identity.Layer(
            new HashSet<Type> { typeof(SetLink), typeof(SetField), typeof(SetRecordFlag) },
            modlist.Release.ToCategory() == GameCategory.Fallout4
                ? new RuntimeStage(ExtenderMessage.F4seReferenceInit, BosFramework.Fallout4Dll) : new RuntimeStage(ExtenderMessage.SkseReferenceInit, BosFramework.SkyrimDll),
            Strings.LayerDescription, types: new HashSet<string>(StringComparer.Ordinal) { "PlacedObject", "PlacedNpc" });
    }

    public override RuntimeLayerInfo Info { get; }

    public override IReadOnlyList<UnreadLines> Problems => [.. _config.Problems, .. _plan.Value.Problems.Lines];

    /// <summary>The installed lines as rules on placed references, each carried as written under its section.</summary>
    public override IReadOnlyList<Rule> Rules =>
    [
        .. _config.Lines.Select(l => new Rule(
            new AnyOf([new RecordTypeIs("PlacedObject"), new RecordTypeIs("PlacedNpc")]), [new FrameworkAction(BosFramework.Id, l.Section, l.Text)], l.Source)),
    ];

    protected override bool Leaves(string recordType) => recordType is not ("PlacedObject" or "PlacedNpc");

    protected override RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType is not ("PlacedObject" or "PlacedNpc") || _config.Lines.Count == 0 || record.Link(RecordLink.BaseObject) is not { } original)
        {
            return null;
        }
        var plan = _plan.Value;
        var place = new Lazy<BosPlace>(() => new BosPlace(record, _modlist, _version.ConditionTypes));
        var (decided, winner, target, passed) = Swap(plan, record, original, place);
        var run = new RuleRun(record, _modlist);
        if (!decided)
        {
            if (winner is null)
            {
                return null;
            }
            run.Undecided(target is { } maybe ? [new SetLink(RecordLink.BaseObject, maybe)] : [], winner.Line.Source);
            return run;
        }
        // a cancelled swap has no properties of its own
        var (won, outweighed) = Properties(plan, record, original, target is null ? null : winner, place);
        // BOS applies one line of each kind, so the lines it passes over give way whole to it; they come first, as the winners are applied last
        foreach (var (entry, other) in Enumerable.Reverse(passed))
        {
            run.Overridden([new SetLink(RecordLink.BaseObject, other), .. Values(entry, record) ?? []], entry.Line.Source, winner!.Line.Source);
        }
        foreach (var (entry, shadowed) in Enumerable.Reverse(outweighed))
        {
            run.Overridden(shadowed, entry.Line.Source, won!.Value.Entry.Line.Source);
        }
        if (winner is not null)
        {
            run.Apply(target is { } swapped ? [new SetLink(RecordLink.BaseObject, swapped)] : [], winner.Line.Source);
        }
        if (won is { } properties)
        {
            run.Apply(properties.Changes, properties.Entry.Line.Source);
        }
        return run;
    }

    // whether the entry's chance passes and what it swaps to; a pass of null, or Known false, where that cannot be told
    private (bool? Passes, bool Known, FormKey? Target) Roll(BosEntry entry, IRecordContext record)
    {
        var several = entry.Swap.Targets.Count > 1;
        var dice = several || !entry.Chance.Certain ? _version.Roll(entry, record) : null;
        bool? passes = entry.Chance.Certain ? true : dice is null ? null : _version.Passes(entry.Chance, dice);
        if (passes == false)
        {
            return (false, true, null);
        }
        return !several ? (passes, !entry.Swap.Undecided, entry.Swap.Targets.Count == 0 ? null : entry.Swap.Targets[0])
            : dice is null ? (passes, false, null)
            : (passes, true, entry.Swap.Targets[(int)dice.Whole((ulong)entry.Swap.Targets.Count - 1)]);
    }

    private IReadOnlyList<Change>? Values(BosEntry entry, IRecordContext record) =>
        entry.Line.Properties is var properties && properties.Ranged ? properties.Changes(_version.Values(entry, record)) : properties.Changes(null);

    // [References] by the reference, then conditional [Forms|...] by base, then [Forms] by base; a line that fails gives way to the next
    // (Manager.cpp:208-247). Undecided: the line that could not be told, if one could. Decided: the line that swaps, with no target when an
    // encounter zone cancels it, and the lines below it that would swap
    private (bool Decided, BosEntry? Entry, FormKey? Target, List<(BosEntry Entry, FormKey Target)> Shadowed) Swap(
        BosPlan plan, IRecordContext record, FormKey original, Lazy<BosPlace> place)
    {
        (BosEntry Entry, FormKey? Target)? won = null;
        List<(BosEntry, FormKey)> shadowed = [];
        foreach (var entries in Stages(plan.References.GetValueOrDefault(record.FormKey), plan.ConditionalForms.GetValueOrDefault(original), plan.Forms.GetValueOrDefault(original), place))
        {
            if (entries is null)
            {
                if (won is null)
                {
                    return (false, null, null, []);
                }
                break;
            }
            foreach (var entry in entries)
            {
                var (passes, known, target) = Roll(entry, record);
                if (won is not null)
                {
                    if (target is { } passed)
                    {
                        shadowed.Add((entry, passed));
                    }
                    continue;
                }
                if (passes is null || !known)
                {
                    return (false, entry, target, []);
                }
                if (target is not { } swapped || BosPlan.BoundType(swapped, _modlist) is not { } type)
                {
                    continue;
                }
                if (type != "LeveledItem" || _version.Leveled == BosLeveled.Placed)
                {
                    won = (entry, swapped);
                }
                else if (place.Value.InEncounterZone)
                {
                    won = (entry, _version.Leveled == BosLeveled.CancelledWhenZoned ? null : swapped);
                }
                else
                {
                    return (false, entry, swapped, []);
                }
            }
        }
        return (true, won?.Entry, won?.Target, shadowed);
    }

    // the swap line's own, then [Transforms] by the reference, then conditional ones by base, then [Transforms] by the original base; the first
    // that counts wins (Manager.cpp:261-274), and none when which does cannot be told; with the lines below it that would count
    private ((BosEntry Entry, IReadOnlyList<Change> Changes)? Won, List<(BosEntry Entry, IReadOnlyList<Change> Changes)> Shadowed) Properties(
        BosPlan plan, IRecordContext record, FormKey original, BosEntry? swap, Lazy<BosPlace> place)
    {
        (BosEntry, IReadOnlyList<Change>)? won = null;
        List<(BosEntry, IReadOnlyList<Change>)> shadowed = [];
        if (swap is not null && swap.Line.Properties.Valid)
        {
            if (Values(swap, record) is not { } own)
            {
                return (null, []);
            }
            won = (swap, own);
        }
        foreach (var entries in Stages(plan.Transforms.GetValueOrDefault(record.FormKey), plan.ConditionalTransforms.GetValueOrDefault(original), plan.Transforms.GetValueOrDefault(original), place))
        {
            if (entries is null)
            {
                if (won is null)
                {
                    return (null, []);
                }
                break;
            }
            foreach (var entry in entries.Where(e => e.Line.Properties.Valid))
            {
                var passes = Roll(entry, record).Passes;
                if (passes == false)
                {
                    continue;
                }
                var changes = Values(entry, record);
                if (won is not null)
                {
                    if (changes is not null)
                    {
                        shadowed.Add((entry, changes));
                    }
                    continue;
                }
                if (passes is null || changes is null)
                {
                    return (null, []);
                }
                won = (entry, changes);
            }
        }
        return (won, shadowed);
    }

    // the lines keyed by the reference, then each group's by base whose conditions hold, then those keyed by base; null where a group's conditions
    // cannot be told
    private IEnumerable<IReadOnlyList<BosEntry>?> Stages(IReadOnlyList<BosEntry>? first, IReadOnlyList<BosGroup>? groups, IReadOnlyList<BosEntry>? last, Lazy<BosPlace> place)
    {
        if (first is not null)
        {
            yield return first;
        }
        foreach (var group in groups ?? [])
        {
            var holds = place.Value.Holds(group.Filter);
            if (holds is null)
            {
                yield return null;
                yield break;
            }
            if (holds == true)
            {
                yield return group.Entries;
                if (_version.FirstGroupOnly)
                {
                    break;
                }
            }
        }
        if (last is not null)
        {
            yield return last;
        }
    }
}
