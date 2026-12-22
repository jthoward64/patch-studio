// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>What Fallout 4's releases share: rolls seeded by the reference's form ID in game.</summary>
internal abstract class BosFallout4(BosSeeds seeds) : BosVersion
{
    public override IReadOnlyList<string> ConditionTypes { get; } = ["Location", "Region", "Keyword", "Cell"];

    public override bool FirstGroupOnly => true;

    // a set that keeps the order its forms were first given in
    public override IReadOnlyList<FormKey>? Drawn(IReadOnlyList<FormKey> written, IModlistContext modlist) => written;

    protected BosDice? Seeded(BosEntry entry, IRecordContext reference, bool fresh) =>
        Repeats(entry.Chance) && seeds.RuntimeId(reference.FormKey) is { } id ? new BosDice(id, fresh) : null;
}

/// <summary>Fallout 4's 1.x (BaseObjectSwapperF4 790dccf).</summary>
internal sealed class BosFallout4First(BosSeeds seeds) : BosFallout4(seeds)
{
    public override string Name => "Fallout 4 1";

    public override BosPropertyRules PropertyRules { get; } = new(Absolute: false, ClearFlags: null);

    public override BosLeveled Leveled => BosLeveled.Placed;

    public override BosKind KindOf(string section) =>
        section == "Forms" ? BosKind.Forms : section.Equals("Transforms", StringComparison.OrdinalIgnoreCase) ? BosKind.Transforms : BosKind.References;

    // a whole percent, with nothing after it read (SwapData.cpp:191-203)
    public override BosChance? Chance(string? field)
    {
        if (field is null || !field.Contains("chance", StringComparison.Ordinal))
        {
            return BosChance.Always;
        }
        var seeding = field.Contains('R', StringComparison.Ordinal) ? BosSeeding.Anew : BosSeeding.Reference;
        var open = field.IndexOf('(', StringComparison.Ordinal);
        var length = open < 0 ? -1 : field.AsSpan(open + 1).IndexOf(')');
        if (length < 0)
        {
            return BosChance.Always with { Seeding = seeding };
        }
        return CNumbers.Stoul(field.Substring(open + 1, length)).Value is { } percent ? new BosChance(percent, seeding, 0) : null;
    }

    // no condition is negated
    public override BosFilter Filter(string conditions, IModlistContext modlist) => new([], [BosCondition.Of(conditions, false, modlist, ConditionTypes)]);

    // each condition on its own holds the lines of every section naming it, the first condition met tried first (Manager.cpp:36-43,266-280)
    public override IReadOnlyList<BosGroup> Groups(IReadOnlyList<BosEntry> loaded, Func<string, BosFilter> filter)
    {
        List<(object Key, BosFilter Filter, List<BosEntry> Entries)> groups = [];
        foreach (var entry in loaded)
        {
            foreach (var condition in entry.Line.Conditions!.Split(',').Select(filter))
            {
                object key = condition.Any[0].Form is { } form ? form : condition.Any[0].Text;
                var group = groups.FindIndex(g => g.Key.Equals(key));
                if (group < 0)
                {
                    groups.Add((key, condition, [entry]));
                }
                else
                {
                    groups[group].Entries.Add(entry);
                }
            }
        }
        return [.. groups.Select(g => new BosGroup(g.Filter, Tried(g.Entries)))];
    }

    public override bool Repeats(BosChance chance) => chance.Seeding != BosSeeding.Anew;

    public override bool Passes(BosChance chance, BosDice dice) => dice.Whole(100) <= chance.Percent;

    // the pick carries on from the chance's generator, a value starts its own (SwapData.cpp:71-88,282-304)
    public override BosDice? Roll(BosEntry entry, IRecordContext reference) => Seeded(entry, reference, fresh: false);

    public override BosDice? Values(BosEntry entry, IRecordContext reference) => Seeded(entry, reference, fresh: true);
}

/// <summary>Fallout 4's 2.x (BaseObjectSwapperF4 5c56fbb).</summary>
internal sealed class BosFallout4Second(BosSeeds seeds, bool rolls) : BosFallout4(seeds)
{
    public override string Name => string.Create(CultureInfo.InvariantCulture, $"Fallout 4 2 {rolls}");

    public override BosPropertyRules PropertyRules { get; } = new(Absolute: true, ClearFlags: "C");

    public override BosLeveled Leveled => BosLeveled.WorkedOutUnlessZoned;

    public override BosChance? Chance(string? field) => field is not null && field.Contains("chance", StringComparison.Ordinal)
        ? BosChance.Of(field, field.Contains('R', StringComparison.Ordinal) ? BosSeeding.Anew : field.Contains('L', StringComparison.Ordinal) ? BosSeeding.Location : BosSeeding.Reference, seeded: false)
        : BosChance.Always;

    // each line is a group of its own, the last first (Manager.cpp:166-174,190-198)
    public override IReadOnlyList<BosGroup> Groups(IReadOnlyList<BosEntry> loaded, Func<string, BosFilter> filter) =>
        [.. Enumerable.Reverse(loaded).Select(e => new BosGroup(filter(e.Line.Conditions!), [e]))];

    public override bool Repeats(BosChance chance) => rolls && chance.Seeding == BosSeeding.Reference;

    public override BosDice? Roll(BosEntry entry, IRecordContext reference) => Seeded(entry, reference, fresh: true);

    public override BosDice? Values(BosEntry entry, IRecordContext reference) => Seeded(entry, reference, fresh: true);
}
