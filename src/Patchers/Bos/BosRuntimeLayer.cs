// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>The base swaps, transforms and flags Base Object Swapper gives placed references from the _SWAP.ini files installed.</summary>
/// <remarks>Conditions are decided on where the reference is placed in the editor; chance rolls, picks among several forms, ranges and leveled
/// targets are decided per reference in game and not simulated.</remarks>
public sealed class BosRuntimeLayer : IRuntimeLayer
{
    private readonly BosConfig _config;
    private readonly IModlistContext _modlist;
    private readonly Lazy<BosPlan> _plan;

    internal BosRuntimeLayer(BosConfig config, IModlistContext modlist)
    {
        _config = config;
        _modlist = modlist;
        _plan = new(() => BosPlan.Make(config, modlist));
    }

    public RuntimeLayerInfo Info { get; } = new(
        "Base Object Swapper (BOS)", new HashSet<Type> { typeof(SetLink), typeof(SetField), typeof(SetRecordFlag) },
        new RuntimeStage(ExtenderMessage.SkseReferenceInit, "po3_BaseObjectSwapper.dll"),
        "Base swaps, transforms and flags Base Object Swapper gives placed references from the _SWAP.ini files installed");

    public IReadOnlyList<string> Problems => _config.Problems;

    /// <summary>The installed lines as rules on placed references, each carried as written under its section.</summary>
    public IReadOnlyList<Rule> Rules =>
    [
        .. _config.Lines.Select(l => new Rule(
            new AnyOf([new RecordTypeIs("PlacedObject"), new RecordTypeIs("PlacedNpc")]), [new FrameworkAction(BosConfig.Framework, l.Section, l.Text)], l.Source)),
    ];

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => Run(record)?.Edits() ?? [];

    public IEnumerable<RuleMatch> Matches(IRecordContext record) => Run(record)?.Matches ?? [];

    private RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType is not ("PlacedObject" or "PlacedNpc") || _config.Lines.Count == 0 || record.Link(RecordLink.BaseObject) is not { } original)
        {
            return null;
        }
        var plan = _plan.Value;
        var place = new Lazy<BosPlace>(() => new BosPlace(record, _modlist));
        var (decided, winner, target) = Swap(plan, record.FormKey, original, place);
        var run = new RuleRun(record, _modlist);
        if (!decided)
        {
            if (winner is null)
            {
                return null;
            }
            run.Undecided(target is { } maybe ? [new SetLink(RecordLink.BaseObject, maybe)] : [], winner.Source);
            return run;
        }
        if (target is { } swapped && swapped != original)
        {
            run.Apply([new SetLink(RecordLink.BaseObject, swapped)], winner!.Source);
        }
        if (Properties(plan, record.FormKey, original, winner, place) is { } found)
        {
            run.Apply(found.Properties.Changes, found.Line.Source);
        }
        return run;
    }

    // [References] by the reference, then conditional [Forms|...] by base, then [Forms] by base, each latest line first; a line that fails gives
    // way to the one before it (Manager.cpp:208-247); when undecided, the line that could not be told if one could
    private (bool Decided, BosLine? Line, FormKey? Target) Swap(BosPlan plan, FormKey reference, FormKey original, Lazy<BosPlace> place)
    {
        foreach (var lines in Stages(plan.References.GetValueOrDefault(reference), plan.SwapGroups, plan.Forms.GetValueOrDefault(original), original, place))
        {
            if (lines is null)
            {
                return (false, null, null);
            }
            foreach (var line in Enumerable.Reverse(lines))
            {
                if (BosChance.Of(line.Chance) < 100 || plan.SwapOf(line).Undecided)
                {
                    return (false, line, plan.SwapOf(line).Target);
                }
                if (plan.SwapOf(line).Target is not { } target || BosPlan.Bound.FirstOrDefault(t => _modlist.IsRecordType(target, t) == true) is not { } type)
                {
                    continue;
                }
                // a leveled list is worked out at the reference's level, and an encounter zone cancels the swap (Manager.cpp:236-247)
                return type != "LeveledItem" ? (true, line, target) : place.Value.InEncounterZone ? (true, null, null) : (false, line, target);
            }
        }
        return (true, null, null);
    }

    // the swap line's own, then [Transforms] by the reference, then conditional ones by base, then [Transforms] by the original base; the first
    // that counts wins (Manager.cpp:261-274); null when none does, or which does cannot be told
    private static (BosLine Line, BosProperties Properties)? Properties(BosPlan plan, FormKey reference, FormKey original, BosLine? winner, Lazy<BosPlace> place)
    {
        if (winner is not null && BosProperties.Parse(winner.Properties) is { Valid: true } own)
        {
            return own.Undecided ? null : (winner, own);
        }
        foreach (var lines in Stages(plan.Transforms.GetValueOrDefault(reference), plan.TransformGroups, plan.Transforms.GetValueOrDefault(original), original, place))
        {
            if (lines is null)
            {
                return null;
            }
            foreach (var line in Enumerable.Reverse(lines))
            {
                if (BosChance.Of(line.Chance) < 100)
                {
                    return null;
                }
                if (BosProperties.Parse(line.Properties) is { Valid: true } properties)
                {
                    return properties.Undecided ? null : (line, properties);
                }
            }
        }
        return null;
    }

    // the lines keyed by the reference, then each passing group's by base, then those keyed by base; null where a group's conditions cannot be told
    private static IEnumerable<List<BosLine>?> Stages(List<BosLine>? first, List<BosGroup> groups, List<BosLine>? last, FormKey original, Lazy<BosPlace> place)
    {
        if (first is not null)
        {
            yield return first;
        }
        foreach (var group in groups)
        {
            if (!group.Lines.TryGetValue(original, out var lines))
            {
                continue;
            }
            var holds = place.Value.Holds(group.Conditions);
            if (holds is null)
            {
                yield return null;
                yield break;
            }
            if (holds == true)
            {
                yield return lines;
            }
        }
        if (last is not null)
        {
            yield return last;
        }
    }
}
