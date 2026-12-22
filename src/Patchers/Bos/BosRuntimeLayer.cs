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
/// anew are carried as possible, and leveled targets are decided in game.</remarks>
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
        var swap = Swap(plan, record, original, place);
        var run = new RuleRun(record, _modlist);
        Note(run, swap);
        if (swap.Untold is { } untold)
        {
            run.Undecided([new SetLink(RecordLink.BaseObject, untold.Target)], untold.Entry.Line.Source);
            return run;
        }
        if (swap.Stopped)
        {
            return run;
        }
        var properties = Properties(plan, record, original, swap, place);
        Note(run, properties);
        if (swap.Won is { } winner)
        {
            run.Apply(winner.Changes, winner.Entry.Line.Source);
        }
        if (properties.Won is { } given)
        {
            run.Apply(given.Changes, given.Entry.Line.Source);
        }
        return run;
    }

    // a line and what it does
    private readonly record struct Doing(BosEntry Entry, IReadOnlyList<Change> Changes);

    // a line only a roll, its own or one before it, keeps from being told
    private readonly record struct Maybe(BosEntry Entry, double Percent, IReadOnlyList<Change> Changes, IReadOnlyList<Change> OneOf);

    // lines tried in turn, of which BOS applies the first that passes
    private sealed class Tries
    {
        // the line that applies; none while any before it may
        public Doing? Won { get; set; }

        // those that may apply, in the order tried
        public List<Maybe> Possible { get; } = [];

        // the one no line below gets past, which is the one that applies or the last that may
        public BosEntry? Last { get; set; }

        public List<Doing> Shadowed { get; } = [];

        // whether lines whose conditions cannot be told come before any that ends it
        public bool Stopped { get; set; }

        // the swap that applies to a target only the game can work out
        public (BosEntry Entry, FormKey Target)? Untold { get; set; }
    }

    // BOS applies one line of each kind, so the lines it passes over give way whole to it; they come first, as the winners are applied last
    private static void Note(RuleRun run, Tries tries)
    {
        foreach (var (entry, changes) in Enumerable.Reverse(tries.Shadowed))
        {
            run.Overridden(changes, entry.Line.Source, tries.Last!.Line.Source);
        }
        foreach (var maybe in tries.Possible)
        {
            run.Possible(maybe.Changes, maybe.Entry.Line.Source, maybe.Percent, maybe.OneOf);
        }
    }

    // whether the entry's chance passes, null where that cannot be told, and what it swaps to: several when which cannot be told
    private (bool? Passes, IReadOnlyList<FormKey> Targets) Roll(BosEntry entry, IRecordContext record)
    {
        var targets = entry.Swap.Targets;
        var dice = targets.Count > 1 || !entry.Chance.Certain ? _version.Roll(entry, record) : null;
        bool? passes = entry.Chance.Certain ? true : dice is null ? null : _version.Passes(entry.Chance, dice);
        return (passes, passes == false || targets.Count <= 1 || dice is null || entry.Swap.Undecided ? targets : [targets[(int)dice.Whole((ulong)targets.Count - 1)]]);
    }

    private static double Percent(BosEntry entry, bool? passes) => passes == true ? 100 : entry.Chance.Percent;

    // what the line's properties do; null when a value is drawn from a range in a way that cannot be told
    private IReadOnlyList<Change>? Values(BosEntry entry, IRecordContext record) =>
        entry.Line.Properties is var properties && properties.Ranged ? properties.Changes(_version.Values(entry, record)) : properties.Changes(null);

    // the properties as written, for values that cannot be told
    private static IReadOnlyList<Change> Written(BosEntry entry) => [new FrameworkAction(BosFramework.Id, "properties", entry.Line.PropertiesText)];

    // [References] by the reference, then conditional [Forms|...] by base, then [Forms] by base; a line that fails gives way to the next
    // (Manager.cpp:208-247); the line that swaps does nothing when an encounter zone cancels it
    private Tries Swap(BosPlan plan, IRecordContext record, FormKey original, Lazy<BosPlace> place)
    {
        var tries = new Tries();
        foreach (var entries in Stages(plan.References.GetValueOrDefault(record.FormKey), plan.ConditionalForms.GetValueOrDefault(original), plan.Forms.GetValueOrDefault(original), place))
        {
            if (entries is null)
            {
                tries.Stopped = tries.Last is null;
                break;
            }
            foreach (var entry in entries)
            {
                var (passes, targets) = Roll(entry, record);
                if (passes == false)
                {
                    continue;
                }
                if (tries.Last is not null)
                {
                    if (targets is [var passed])
                    {
                        tries.Shadowed.Add(new(entry, [Based(passed), .. Values(entry, record) ?? []]));
                    }
                    continue;
                }
                var placeable = targets.Where(t => BosPlan.BoundType(t, _modlist) is not null).ToList();
                if (placeable.Count == 0)
                {
                    continue;
                }
                var leveled = placeable.Where(t => _version.Leveled != BosLeveled.Placed && BosPlan.BoundType(t, _modlist) == "LeveledItem").ToHashSet();
                var zoned = leveled.Count > 0 && place.Value.InEncounterZone;
                IReadOnlyList<Change> gives = [.. placeable.Where(t => !(zoned && _version.Leveled == BosLeveled.CancelledWhenZoned && leveled.Contains(t))).Select(Based)];
                if (passes is null || targets.Count > 1 || tries.Possible.Count > 0)
                {
                    var own = Values(entry, record) ?? Written(entry);
                    tries.Possible.Add(gives.Count == 1 ? new(entry, Percent(entry, passes), [.. gives, .. own], []) : new(entry, Percent(entry, passes), own, gives));
                    // a target that cannot be placed gives way to the next line
                    tries.Last = passes == true && placeable.Count == targets.Count ? entry : null;
                }
                else if (leveled.Count > 0 && !zoned)
                {
                    tries.Untold = (entry, placeable[0]);
                    return tries;
                }
                else
                {
                    (tries.Won, tries.Last) = (new(entry, gives), entry);
                }
            }
        }
        return tries;
    }

    private static SetLink Based(FormKey form) => new(RecordLink.BaseObject, form);

    // the swap line's own, then [Transforms] by the reference, then conditional ones by base, then [Transforms] by the original base; the first
    // that counts wins (Manager.cpp:261-274); with a swap that is only possible, its own come with it and the rest where a base it may leave has none
    private Tries Properties(BosPlan plan, IRecordContext record, FormKey original, Tries swap, Lazy<BosPlace> place)
    {
        var tries = new Tries();
        // a cancelled swap has no properties of its own
        if (swap.Won is { Changes.Count: > 0, Entry: { Line.Properties.Valid: true } swapped })
        {
            tries.Last = swapped;
            if (Values(swapped, record) is { } own)
            {
                tries.Won = new(swapped, own);
            }
            else
            {
                tries.Possible.Add(new(swapped, 100, Written(swapped), []));
            }
        }
        var having = swap.Possible.Count(m => m.Entry.Line.Properties.Valid);
        if (having > 0 && having == swap.Possible.Count && swap.Last is not null)
        {
            return tries;
        }
        foreach (var entries in Stages(plan.Transforms.GetValueOrDefault(record.FormKey), plan.ConditionalTransforms.GetValueOrDefault(original), plan.Transforms.GetValueOrDefault(original), place))
        {
            if (entries is null)
            {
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
                if (tries.Last is not null)
                {
                    if (changes is not null)
                    {
                        tries.Shadowed.Add(new(entry, changes));
                    }
                    continue;
                }
                if (passes == true)
                {
                    tries.Last = entry;
                    if (changes is not null && having == 0 && tries.Possible.Count == 0)
                    {
                        tries.Won = new(entry, changes);
                        continue;
                    }
                }
                tries.Possible.Add(new(entry, Percent(entry, passes), changes ?? Written(entry), []));
            }
        }
        return tries;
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
