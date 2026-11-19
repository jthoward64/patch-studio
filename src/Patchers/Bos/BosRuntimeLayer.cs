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
/// <remarks>Conditions are decided on where the reference is placed in the editor; chance rolls, picks among several forms, ranges and leveled
/// targets are decided per reference in game and not simulated.</remarks>
public sealed class BosRuntimeLayer : IRuntimeLayer
{
    private readonly BosConfig _config;
    private readonly IModlistContext _modlist;
    private readonly Lazy<BosPlan> _plan;

    // the Fallout 4 build, which differs where docs/rule-syntax/bos.md's "Fallout 4 differences" says
    private readonly bool _fallout4;

    internal BosRuntimeLayer(BosConfig config, IModlistContext modlist)
    {
        _config = config;
        _modlist = modlist;
        _fallout4 = modlist.Release.ToCategory() == GameCategory.Fallout4;
        _plan = new(() => BosPlan.Make(config, modlist, _fallout4));
        Info = new(
            "Base Object Swapper (BOS)", new HashSet<Type> { typeof(SetLink), typeof(SetField), typeof(SetRecordFlag) },
            _fallout4 ? new RuntimeStage(ExtenderMessage.F4seReferenceInit, "po3_BaseObjectSwapperF4.dll") : new RuntimeStage(ExtenderMessage.SkseReferenceInit, "po3_BaseObjectSwapper.dll"),
            "Base swaps, transforms and flags Base Object Swapper gives placed references from the _SWAP.ini files installed");
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems => [.. _config.Problems, .. _plan.Value.Problems.Lines];

    public IReadOnlySet<string> ProblemFiles => _config.ProblemFiles.Union(_plan.Value.Problems.Files, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);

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
        var (decided, winner, target, passed) = Swap(plan, record.FormKey, original, place);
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
        // a cancelled swap has no properties of its own
        var (won, outweighed) = Properties(plan, record.FormKey, original, target is null ? null : winner, place);
        // BOS applies one line of each kind, so the lines it passes over give way whole to it; they come first, as the winners are applied last
        foreach (var (line, other) in Enumerable.Reverse(passed))
        {
            run.Overridden([new SetLink(RecordLink.BaseObject, other), .. BosProperties.Parse(line.Properties) is { Valid: true, Undecided: false } own ? own.Changes : []], line.Source, winner!.Source);
        }
        foreach (var (line, shadowed) in Enumerable.Reverse(outweighed))
        {
            run.Overridden(shadowed.Changes, line.Source, won!.Value.Line.Source);
        }
        if (winner is not null)
        {
            run.Apply(target is { } swapped ? [new SetLink(RecordLink.BaseObject, swapped)] : [], winner.Source);
        }
        if (won is { } properties)
        {
            run.Apply(properties.Properties.Changes, properties.Line.Source);
        }
        return run;
    }

    // [References] by the reference, then conditional [Forms|...] by base, then [Forms] by base, each latest line first; a line that fails gives
    // way to the one before it (Manager.cpp:208-247). Undecided: the line that could not be told, if one could. Decided: the line that swaps,
    // with no target when an encounter zone cancels it, and the lines below it that would swap
    private (bool Decided, BosLine? Line, FormKey? Target, List<(BosLine Line, FormKey Target)> Shadowed) Swap(
        BosPlan plan, FormKey reference, FormKey original, Lazy<BosPlace> place)
    {
        (BosLine Line, FormKey? Target)? won = null;
        List<(BosLine, FormKey)> shadowed = [];
        foreach (var lines in Stages(plan.References.GetValueOrDefault(reference), plan.SwapGroups, plan.Forms.GetValueOrDefault(original), original, place, _fallout4))
        {
            if (lines is null)
            {
                if (won is null)
                {
                    return (false, null, null, []);
                }
                break;
            }
            foreach (var line in Enumerable.Reverse(lines))
            {
                var swap = plan.SwapOf(line);
                if (won is not null)
                {
                    if (swap.Target is { } passed)
                    {
                        shadowed.Add((line, passed));
                    }
                    continue;
                }
                if (BosChance.Of(line.Chance) < 100 || swap.Undecided)
                {
                    return (false, line, swap.Target, []);
                }
                if (swap.Target is not { } target || BosPlan.Bound.FirstOrDefault(t => _modlist.IsRecordType(target, t) == true) is not { } type)
                {
                    continue;
                }
                // a leveled list is worked out at the reference's level, and an encounter zone cancels the swap (Manager.cpp:236-247), where
                // in Fallout 4 it leaves the leveled list the base (F:src/Manager.cpp:246-254)
                if (type == "LeveledItem" && !place.Value.InEncounterZone)
                {
                    return (false, line, target, []);
                }
                won = (line, type == "LeveledItem" && !_fallout4 ? null : target);
            }
        }
        return (true, won?.Line, won?.Target, shadowed);
    }

    // the swap line's own, then [Transforms] by the reference, then conditional ones by base, then [Transforms] by the original base; the first
    // that counts wins (Manager.cpp:261-274), and none when which does cannot be told; with the lines below it that would count
    private ((BosLine Line, BosProperties Properties)? Won, List<(BosLine Line, BosProperties Properties)> Shadowed) Properties(
        BosPlan plan, FormKey reference, FormKey original, BosLine? swapLine, Lazy<BosPlace> place)
    {
        (BosLine, BosProperties)? won = null;
        List<(BosLine, BosProperties)> shadowed = [];
        if (swapLine is not null && BosProperties.Parse(swapLine.Properties) is { Valid: true } own)
        {
            if (own.Undecided)
            {
                return (null, []);
            }
            won = (swapLine, own);
        }
        foreach (var lines in Stages(plan.Transforms.GetValueOrDefault(reference), plan.TransformGroups, plan.Transforms.GetValueOrDefault(original), original, place, _fallout4))
        {
            if (lines is null)
            {
                if (won is null)
                {
                    return (null, []);
                }
                break;
            }
            foreach (var line in Enumerable.Reverse(lines))
            {
                var properties = BosProperties.Parse(line.Properties);
                if (won is not null)
                {
                    if (properties is { Valid: true, Undecided: false })
                    {
                        shadowed.Add((line, properties));
                    }
                    continue;
                }
                if (BosChance.Of(line.Chance) < 100 || properties is { Valid: true, Undecided: true })
                {
                    return (null, []);
                }
                if (properties.Valid)
                {
                    won = (line, properties);
                }
            }
        }
        return (won, shadowed);
    }

    // the lines keyed by the reference, then each passing group's by base, then those keyed by base; null where a group's conditions cannot be told.
    // Fallout 4 tries only the first passing group, each one line (F:src/Manager.cpp:166-174,190-198)
    private static IEnumerable<List<BosLine>?> Stages(
        List<BosLine>? first, List<BosGroup> groups, List<BosLine>? last, FormKey original, Lazy<BosPlace> place, bool firstGroupOnly)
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
                if (firstGroupOnly)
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
