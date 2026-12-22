// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>What Skyrim's releases share: rolls seeded by the reference's own ID and plugin, and several keys to a line.</summary>
internal abstract class BosSkyrim(BosSeeds seeds) : BosVersion
{
    public override BosLeveled Leveled => BosLeveled.CancelledWhenZoned;

    public override bool ListsKeys => true;

    protected BosSeeds Seeds => seeds;

    public override IReadOnlyList<FormKey>? Sorted(IReadOnlyList<FormKey> forms) => seeds.Sorted(forms);

    public override IReadOnlyList<FormKey>? Drawn(IReadOnlyList<FormKey> written, IModlistContext modlist) => Sorted(written);
}

/// <summary>Skyrim's 3.x (BaseObjectSwapper c0b9c09), whose rolls no longer depend on the load order from 3.4.1 (a90a1c2).</summary>
internal sealed class BosSkyrimThird(BosSeeds seeds, Version? installed) : BosSkyrim(seeds)
{
    private readonly bool _rolls = installed is { Major: 3 } && installed >= new Version(3, 4, 1);

    public override string Name => $"Skyrim 3 {_rolls}";

    public override IReadOnlyList<string> ConditionTypes { get; } = ["Location", "Region", "Keyword", "Cell", "Worldspace"];

    public override BosPropertyRules PropertyRules { get; } = new(Absolute: true, ClearFlags: "C");

    public override BosChance? Chance(string? field) => field is not null && field.Contains("chance", StringComparison.Ordinal)
        ? BosChance.Of(field, field.Contains('R', StringComparison.Ordinal) ? BosSeeding.Anew : field.Contains('L', StringComparison.Ordinal) ? BosSeeding.Location : BosSeeding.Reference, seeded: true)
        : BosChance.Always;

    // sections of the same conditions in a file are one group; the last by the file's name and the conditions' text first (Manager.cpp:50,163)
    public override IReadOnlyList<BosGroup> Groups(IReadOnlyList<BosEntry> loaded, Func<string, BosFilter> filter) =>
    [
        .. loaded.GroupBy(e => $"{e.Line.Source.Path}|{e.Line.Conditions}", StringComparer.Ordinal).OrderByDescending(g => g.Key, StringComparer.Ordinal)
            .Select(g => new BosGroup(filter(g.First().Line.Conditions!), Tried([.. g]))),
    ];

    // 3.5 sorts the forms by their IDs; before it they kept the order given
    public override IReadOnlyList<FormKey>? Drawn(IReadOnlyList<FormKey> written, IModlistContext modlist) =>
        installed is { Major: 3, Minor: < 5 } ? written : base.Drawn(written, modlist);

    public override bool Repeats(BosChance chance) => _rolls && (chance.Seeding == BosSeeding.Reference || (chance.Seeding == BosSeeding.Anew && chance.Seed != 0));

    public override BosDice? Roll(BosEntry entry, IRecordContext reference) =>
        !Repeats(entry.Chance) ? null
        : entry.Chance is { Seeding: BosSeeding.Anew } chance ? new BosDice(chance.Seed, fresh: true)
        : Seeds.OfReference(reference) is { } seed ? new BosDice(seed, fresh: true) : null;

    public override BosDice? Values(BosEntry entry, IRecordContext reference) => Roll(entry, reference);

    // seeded by what the line gives alone, 0 without (RNG.cpp:59-62)
    public override BosDice? Assignment(BosLine line) =>
        _rolls && line.Chance is { } chance && !(chance.Seeding == BosSeeding.Anew && chance.Seed == 0) ? new BosDice(chance.Seed, fresh: true) : null;
}

/// <summary>Skyrim's 4.x (BaseObjectSwapper v4.0.0, eb604b9).</summary>
internal sealed class BosSkyrimFourth(BosSeeds seeds, bool rolls) : BosSkyrim(seeds)
{
    // the multi-character constant 'TRF' as MSVC packs it, which sets values' draws apart from the chance's (SwapData.cpp:41-46)
    private const ulong ValuesMark = 0x545246;

    public override string Name => $"Skyrim 4 {rolls}";

    public override string Folder => "BaseObjectSwapper/";

    public override IReadOnlyList<string> ConditionTypes { get; } = ["Location", "Region", "Keyword", "Cell", "Worldspace", "FormList"];

    public override BosPropertyRules PropertyRules { get; } = new(Absolute: true, ClearFlags: "flagsC");

    public override BosChance? Chance(string? field) => field is null || field.Equals("NONE", StringComparison.OrdinalIgnoreCase) ? BosChance.Always
        : field.Contains("chanceR", StringComparison.Ordinal) ? BosChance.Of(field, BosSeeding.Anew, seeded: true)
        : field.Contains("chanceL", StringComparison.Ordinal) ? BosChance.Of(field, BosSeeding.Location, seeded: true)
        : field.Contains("chance", StringComparison.Ordinal) ? BosChance.Of(field, BosSeeding.Reference, seeded: true)
        : BosChance.Always;

    // A+B needs both, a * after any - is part of a keyword's editor ID, and conditions are trimmed (ConditionalData.cpp:39-117)
    public override BosFilter Filter(string conditions, IModlistContext modlist)
    {
        var written = conditions.Split(',').Select(c => c.Trim()).Where(c => c.Length > 0 && !c.Equals("NONE", StringComparison.OrdinalIgnoreCase)).ToLookup(c => c.Contains('+', StringComparison.Ordinal));
        return new BosFilter(
            [.. written[true].Select(g => (IReadOnlyList<BosCondition>)[.. g.Split('+').Select(c => c.Trim()).Where(c => c.Length > 0).Select(Read)]).Where(g => g.Count > 0)],
            [.. written[false].Select(Read)]);

        BosCondition Read(string text)
        {
            var negated = text[0] == '-';
            var bare = negated ? text[1..] : text;
            return bare is ['*', .. var part] ? new BosCondition(part, negated, true, null, null) : BosCondition.Of(bare, negated, modlist, ConditionTypes);
        }
    }

    // the last file first, but within it the first line first (Manager.cpp:5-27)
    public override IReadOnlyList<BosEntry> Tried(IReadOnlyList<BosEntry> loaded) => [.. loaded.GroupBy(e => e.Line.Source.Path).Reverse().SelectMany(g => g)];

    public override IReadOnlyList<BosGroup> Groups(IReadOnlyList<BosEntry> loaded, Func<string, BosFilter> filter) =>
        [.. Tried(loaded).GroupBy(e => (e.Line.Source.Path, e.Line.Section)).Select(g => new BosGroup(filter(g.First().Line.Conditions!), [.. g]))];

    // targets that cannot be placed are left out before the draw (SwapData.cpp:69-84)
    public override IReadOnlyList<FormKey>? Drawn(IReadOnlyList<FormKey> written, IModlistContext modlist) =>
        base.Drawn([.. written.Where(f => BosPlan.BoundType(f, modlist) is not null)], modlist);

    public override bool Repeats(BosChance chance) => rolls && (chance.Seeding == BosSeeding.Reference || (chance.Seeding == BosSeeding.Anew && chance.Seed != 0));

    public override BosDice? Roll(BosEntry entry, IRecordContext reference) => Mixed(entry, reference, LineHash(entry.Line));

    public override BosDice? Values(BosEntry entry, IRecordContext reference) => Mixed(entry, reference, BoostHash.Combine(LineHash(entry.Line), ValuesMark));

    public override BosDice? Assignment(BosLine line) =>
        rolls && line.Chance is { } chance ? new BosDice(BoostHash.Combine(chance.Seed, LineHash(line)), fresh: false) : null;

    private BosDice? Mixed(BosEntry entry, IRecordContext reference, ulong hash) =>
        Repeats(entry.Chance) && Seeds.OfReference(reference) is { } seed
            ? new BosDice(BoostHash.Combine(BoostHash.Combine(seed, hash), entry.Chance.Seed), fresh: false)
            : null;

    private static ulong LineHash(BosLine line) => BoostHash.Combine(0, Encoding.UTF8.GetBytes(line.Text));
}
